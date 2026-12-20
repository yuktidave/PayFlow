using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.DTOs;
using PayFlow.Api.Entities;
using PayFlow.Api.Enums;
using PayFlow.Api.Exceptions;

namespace PayFlow.Api.Services;

public class PaymentService : IPaymentService
{
    private static readonly string[] FailureReasons =
    {
        "Insufficient funds",
        "Card declined by issuer",
        "Payment timed out",
        "Failed fraud screening"
    };

    private readonly PayFlowDbContext _db;
    private readonly ITransactionService _transactions;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(PayFlowDbContext db, ITransactionService transactions, ILogger<PaymentService> logger)
    {
        _db = db;
        _transactions = transactions;
        _logger = logger;
    }

    public async Task<TransactionDto> SimulateAsync(SimulatePaymentRequest request)
    {
        Order? order = null;
        int customerId;
        decimal amount;

        if (request.OrderId.HasValue)
        {
            order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId.Value)
                    ?? throw new NotFoundException($"Order {request.OrderId} was not found.");

            // Duplicate-payment guards
            if (order.Status == OrderStatus.Paid)
                throw new ConflictException($"Order {order.OrderNumber} has already been paid.");
            if (order.Status == OrderStatus.Cancelled)
                throw new BusinessRuleException($"Order {order.OrderNumber} is cancelled and cannot be paid.");
            if (await _db.Transactions.AnyAsync(t => t.OrderId == order.Id && t.Status == TransactionStatus.Pending))
                throw new ConflictException($"Order {order.OrderNumber} already has a pending payment. Resolve it first.");

            customerId = order.CustomerId;
            amount = request.Amount ?? order.Amount; // a different amount simulates a short/over payment
        }
        else
        {
            if (!request.CustomerId.HasValue)
                throw new BusinessRuleException("Select a customer when recording a payment without an order.");
            if (!request.Amount.HasValue)
                throw new BusinessRuleException("Enter an amount when recording a payment without an order.");
            if (!await _db.Customers.AnyAsync(c => c.Id == request.CustomerId.Value))
                throw new NotFoundException($"Customer {request.CustomerId} was not found.");

            customerId = request.CustomerId.Value;
            amount = request.Amount.Value;
        }

        if (amount <= 0) throw new BusinessRuleException("Amount must be greater than zero.");

        var outcome = ResolveOutcome(request.Outcome);
        var now = DateTime.UtcNow;

        var transaction = new Transaction
        {
            ReferenceId = await GenerateReferenceAsync(),
            OrderId = order?.Id,
            CustomerId = customerId,
            Amount = decimal.Round(amount, 2),
            Status = outcome,
            PaymentMethod = request.PaymentMethod,
            SubmittedOrderRef = string.IsNullOrWhiteSpace(request.SubmittedOrderRef) ? null : request.SubmittedOrderRef.Trim(),
            FailureReason = outcome == TransactionStatus.Failed ? PickFailureReason() : null,
            CreatedAt = now,
            ProcessedAt = outcome == TransactionStatus.Pending ? null : now
        };

        if (outcome == TransactionStatus.Successful && order != null)
            order.Status = OrderStatus.Paid;

        // One SaveChanges = one database transaction: the payment and the order update succeed or fail together.
        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Transaction {ReferenceId} created with status {Status} for {Amount}",
            transaction.ReferenceId, transaction.Status, transaction.Amount);

        return await _transactions.GetAsync(transaction.Id);
    }

    public async Task<TransactionDto> ResolvePendingAsync(int transactionId, TransactionStatus outcome)
    {
        if (outcome == TransactionStatus.Pending)
            throw new BusinessRuleException("A pending payment can only be resolved to Successful or Failed.");

        var transaction = await _db.Transactions.Include(t => t.Order).FirstOrDefaultAsync(t => t.Id == transactionId)
                          ?? throw new NotFoundException($"Transaction {transactionId} was not found.");

        if (transaction.Status != TransactionStatus.Pending)
            throw new ConflictException($"Only pending transactions can be resolved. This one is {transaction.Status}.");

        transaction.Status = outcome;
        transaction.ProcessedAt = DateTime.UtcNow;

        if (outcome == TransactionStatus.Failed)
            transaction.FailureReason = PickFailureReason();
        else if (transaction.Order is { Status: OrderStatus.Unpaid })
            transaction.Order.Status = OrderStatus.Paid;

        await _db.SaveChangesAsync();
        _logger.LogInformation("Pending transaction {ReferenceId} resolved as {Status}", transaction.ReferenceId, outcome);
        return await _transactions.GetAsync(transactionId);
    }

    private static TransactionStatus ResolveOutcome(SimulatedOutcome requested) => requested switch
    {
        SimulatedOutcome.Successful => TransactionStatus.Successful,
        SimulatedOutcome.Failed => TransactionStatus.Failed,
        SimulatedOutcome.Pending => TransactionStatus.Pending,
        _ => Random.Shared.NextDouble() switch
        {
            < 0.70 => TransactionStatus.Successful,
            < 0.85 => TransactionStatus.Failed,
            _ => TransactionStatus.Pending
        }
    };

    private static string PickFailureReason() => FailureReasons[Random.Shared.Next(FailureReasons.Length)];

    private async Task<string> GenerateReferenceAsync()
    {
        string reference;
        do
        {
            reference = $"TXN-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";
        } while (await _db.Transactions.AnyAsync(t => t.ReferenceId == reference));
        return reference;
    }
}
