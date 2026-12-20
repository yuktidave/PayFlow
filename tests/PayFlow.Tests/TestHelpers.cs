using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PayFlow.Api.Data;
using PayFlow.Api.Entities;
using PayFlow.Api.Enums;
using PayFlow.Api.Services;

namespace PayFlow.Tests;

/// <summary>Builds an isolated in-memory database and the services under test.</summary>
public class TestHarness
{
    public PayFlowDbContext Db { get; }
    public TransactionService Transactions { get; }
    public PaymentService Payments { get; }
    public ReconciliationService Reconciliation { get; }

    public TestHarness()
    {
        var options = new DbContextOptionsBuilder<PayFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        Db = new PayFlowDbContext(options);
        Transactions = new TransactionService(Db);
        Payments = new PaymentService(Db, Transactions, NullLogger<PaymentService>.Instance);
        Reconciliation = new ReconciliationService(Db, NullLogger<ReconciliationService>.Instance);
    }

    public async Task<Customer> AddCustomerAsync(string name = "Test Customer")
    {
        var customer = new Customer
        {
            FullName = name,
            Email = $"{Guid.NewGuid():N}@test.example.com",
            CreatedAt = DateTime.UtcNow
        };
        Db.Customers.Add(customer);
        await Db.SaveChangesAsync();
        return customer;
    }

    public async Task<Order> AddOrderAsync(Customer customer, decimal amount = 100m, OrderStatus status = OrderStatus.Unpaid)
    {
        var order = new Order
        {
            OrderNumber = $"ORD-TEST-{Guid.NewGuid():N}"[..24],
            CustomerId = customer.Id,
            Amount = amount,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        Db.Orders.Add(order);
        await Db.SaveChangesAsync();
        return order;
    }

    public async Task<Transaction> AddTransactionAsync(Customer customer, Order? order, decimal amount,
        TransactionStatus status = TransactionStatus.Successful)
    {
        var transaction = new Transaction
        {
            ReferenceId = $"TXN-{Guid.NewGuid():N}"[..16],
            CustomerId = customer.Id,
            OrderId = order?.Id,
            Amount = amount,
            Status = status,
            PaymentMethod = PaymentMethod.Card,
            CreatedAt = DateTime.UtcNow
        };
        Db.Transactions.Add(transaction);
        await Db.SaveChangesAsync();
        return transaction;
    }
}
