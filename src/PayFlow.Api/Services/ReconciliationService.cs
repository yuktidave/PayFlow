using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.DTOs;
using PayFlow.Api.Entities;
using PayFlow.Api.Enums;
using PayFlow.Api.Exceptions;

namespace PayFlow.Api.Services;

public class ReconciliationService : IReconciliationService
{
    private readonly PayFlowDbContext _db;
    private readonly ILogger<ReconciliationService> _logger;

    public ReconciliationService(PayFlowDbContext db, ILogger<ReconciliationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    private static IQueryable<ReconciliationDto> Project(IQueryable<Reconciliation> query) =>
        query.Select(r => new ReconciliationDto
        {
            Id = r.Id,
            TransactionId = r.TransactionId,
            ReferenceId = r.Transaction.ReferenceId,
            TransactionDate = r.Transaction.CreatedAt,
            OrderId = r.OrderId,
            OrderNumber = r.Order != null ? r.Order.OrderNumber : null,
            CustomerName = r.Transaction.Customer.FullName,
            SubmittedOrderRef = r.Transaction.SubmittedOrderRef,
            ExpectedAmount = r.ExpectedAmount,
            ReceivedAmount = r.ReceivedAmount,
            Difference = r.ExpectedAmount.HasValue ? r.ReceivedAmount - r.ExpectedAmount.Value : (decimal?)null,
            Status = r.Status,
            Notes = r.Notes,
            ReconciledBy = r.ReconciledByUser != null ? r.ReconciledByUser.FullName : null,
            ReconciledAt = r.ReconciledAt
        });

    public async Task<ReconciliationSummaryDto> GetSummaryAsync()
    {
        var counts = await _db.Reconciliations
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int CountOf(ReconciliationStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        return new ReconciliationSummaryDto
        {
            Matched = CountOf(ReconciliationStatus.Matched),
            AmountMismatch = CountOf(ReconciliationStatus.AmountMismatch),
            Unmatched = CountOf(ReconciliationStatus.Unmatched),
            Duplicate = CountOf(ReconciliationStatus.Duplicate),
            Reconciled = CountOf(ReconciliationStatus.Reconciled),
            AwaitingCheck = await _db.Transactions.CountAsync(t =>
                t.Status == TransactionStatus.Successful && t.Reconciliation == null)
        };
    }

    public async Task<PagedResult<ReconciliationDto>> ListAsync(ReconciliationStatus? status, string? search, int page, int pageSize)
    {
        var query = _db.Reconciliations.AsNoTracking();

        if (status.HasValue) query = query.Where(r => r.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => r.Transaction.ReferenceId.Contains(term) ||
                                     (r.Order != null && r.Order.OrderNumber.Contains(term)) ||
                                     r.Transaction.Customer.FullName.Contains(term));
        }

        return await PagedResult<ReconciliationDto>.CreateAsync(
            Project(query.OrderByDescending(r => r.Transaction.CreatedAt)), page, pageSize);
    }

    /// <summary>Checks every successful transaction that has no reconciliation record yet.</summary>
    public async Task<ReconciliationRunResultDto> RunAsync()
    {
        var toCheck = await _db.Transactions
            .Include(t => t.Order)
            .Where(t => t.Status == TransactionStatus.Successful && t.Reconciliation == null)
            .OrderBy(t => t.Id)
            .ToListAsync();

        var result = new ReconciliationRunResultDto { Processed = toCheck.Count };

        foreach (var transaction in toCheck)
        {
            var record = Build(transaction, transaction.Order, await IsDuplicateAsync(transaction));
            _db.Reconciliations.Add(record);

            switch (record.Status)
            {
                case ReconciliationStatus.Matched: result.Matched++; break;
                case ReconciliationStatus.AmountMismatch: result.AmountMismatch++; break;
                case ReconciliationStatus.Unmatched: result.Unmatched++; break;
                case ReconciliationStatus.Duplicate: result.Duplicate++; break;
            }
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("Reconciliation run processed {Count} transactions", result.Processed);
        return result;
    }

    public async Task<ReconciliationDto> ReconcileAsync(int transactionId, int userId, string? notes)
    {
        var transaction = await _db.Transactions
                              .Include(t => t.Order)
                              .Include(t => t.Reconciliation)
                              .FirstOrDefaultAsync(t => t.Id == transactionId)
                          ?? throw new NotFoundException($"Transaction {transactionId} was not found.");

        // Rule: only successful money can be reconciled.
        if (transaction.Status != TransactionStatus.Successful)
            throw new BusinessRuleException(
                $"Transaction {transaction.ReferenceId} is {transaction.Status}. Only successful transactions can be reconciled.");

        var record = transaction.Reconciliation;
        var isNewRecord = record is null;
        record ??= Build(transaction, transaction.Order, await IsDuplicateAsync(transaction));

        switch (record.Status)
        {
            case ReconciliationStatus.Reconciled:
                throw new ConflictException("This transaction has already been reconciled.");
            case ReconciliationStatus.Unmatched:
                throw new ConflictException("This payment has no order. Link it to an order before reconciling.");
            case ReconciliationStatus.Duplicate:
                throw new ConflictException("This is a duplicate payment for an order that is already covered. It cannot be reconciled.");
            case ReconciliationStatus.AmountMismatch when string.IsNullOrWhiteSpace(notes):
                throw new BusinessRuleException("Add a note explaining the amount difference to reconcile this transaction.");
        }

        // Only touch the database after every rule has passed.
        if (isNewRecord) _db.Reconciliations.Add(record);

        record.Status = ReconciliationStatus.Reconciled;
        record.Notes = string.IsNullOrWhiteSpace(notes) ? record.Notes : notes.Trim();
        record.ReconciledByUserId = userId;
        record.ReconciledAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        _logger.LogInformation("Transaction {ReferenceId} reconciled by user {UserId}", transaction.ReferenceId, userId);
        return await GetByTransactionAsync(transactionId);
    }

    public async Task<ReconciliationDto> LinkOrderAsync(int transactionId, int orderId)
    {
        var transaction = await _db.Transactions
                              .Include(t => t.Reconciliation)
                              .FirstOrDefaultAsync(t => t.Id == transactionId)
                          ?? throw new NotFoundException($"Transaction {transactionId} was not found.");

        if (transaction.Status != TransactionStatus.Successful)
            throw new BusinessRuleException("Only successful transactions can be linked to an order.");
        if (transaction.OrderId.HasValue)
            throw new ConflictException("This transaction is already linked to an order.");

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId)
                    ?? throw new NotFoundException($"Order {orderId} was not found.");
        if (order.Status == OrderStatus.Cancelled)
            throw new BusinessRuleException("A payment cannot be linked to a cancelled order.");

        var orderAlreadyCovered = await _db.Transactions.AnyAsync(t =>
            t.OrderId == orderId && t.Status == TransactionStatus.Successful && t.Id != transactionId);

        transaction.OrderId = orderId;
        if (!orderAlreadyCovered && order.Status == OrderStatus.Unpaid)
            order.Status = OrderStatus.Paid;

        var record = transaction.Reconciliation;
        if (record is null)
        {
            record = new Reconciliation { TransactionId = transaction.Id, CreatedAt = DateTime.UtcNow };
            _db.Reconciliations.Add(record);
        }
        record.OrderId = orderId;
        record.ExpectedAmount = order.Amount;
        record.ReceivedAmount = transaction.Amount;
        record.Status = ReconciliationRules.Classify(transaction.Amount, order.Amount, orderAlreadyCovered);

        await _db.SaveChangesAsync();
        _logger.LogInformation("Transaction {ReferenceId} linked to order {OrderNumber}", transaction.ReferenceId, order.OrderNumber);
        return await GetByTransactionAsync(transactionId);
    }

    private Task<ReconciliationDto> GetByTransactionAsync(int transactionId) =>
        Project(_db.Reconciliations.AsNoTracking().Where(r => r.TransactionId == transactionId)).FirstAsync();

    /// <summary>A payment is a duplicate when an earlier successful payment already exists for the same order.</summary>
    private async Task<bool> IsDuplicateAsync(Transaction transaction) =>
        transaction.OrderId.HasValue &&
        await _db.Transactions.AnyAsync(t =>
            t.OrderId == transaction.OrderId && t.Status == TransactionStatus.Successful && t.Id < transaction.Id);

    private static Reconciliation Build(Transaction transaction, Order? order, bool isDuplicate) => new()
    {
        TransactionId = transaction.Id,
        OrderId = transaction.OrderId,
        ExpectedAmount = order?.Amount,
        ReceivedAmount = transaction.Amount,
        Status = ReconciliationRules.Classify(transaction.Amount, order?.Amount, isDuplicate),
        CreatedAt = DateTime.UtcNow
    };
}
