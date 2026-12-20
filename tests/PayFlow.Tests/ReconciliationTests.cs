using PayFlow.Api.Enums;
using PayFlow.Api.Exceptions;
using PayFlow.Api.Services;

namespace PayFlow.Tests;

public class ReconciliationRulesTests
{
    [Theory]
    [InlineData(100.00, null, false, ReconciliationStatus.Unmatched)]
    [InlineData(100.00, null, true, ReconciliationStatus.Unmatched)]
    [InlineData(100.00, 100.00, false, ReconciliationStatus.Matched)]
    [InlineData(115.00, 100.00, false, ReconciliationStatus.AmountMismatch)]
    [InlineData(90.00, 100.00, false, ReconciliationStatus.AmountMismatch)]
    [InlineData(100.00, 100.00, true, ReconciliationStatus.Duplicate)]
    public void Classify_returns_the_expected_status(double received, double? expected, bool duplicate, ReconciliationStatus status)
    {
        var result = ReconciliationRules.Classify((decimal)received, expected.HasValue ? (decimal)expected.Value : null, duplicate);
        Assert.Equal(status, result);
    }
}

public class ReconciliationServiceTests
{
    [Fact]
    public async Task Run_classifies_matched_mismatched_unmatched_and_duplicate_payments()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();

        var exact = await ctx.AddOrderAsync(customer, 100m);
        var short_ = await ctx.AddOrderAsync(customer, 200m);
        var twice = await ctx.AddOrderAsync(customer, 300m);

        await ctx.AddTransactionAsync(customer, exact, 100m);
        await ctx.AddTransactionAsync(customer, short_, 180m);
        await ctx.AddTransactionAsync(customer, twice, 300m);
        await ctx.AddTransactionAsync(customer, twice, 300m);       // second payment for the same order
        await ctx.AddTransactionAsync(customer, null, 55m);         // no order
        await ctx.AddTransactionAsync(customer, exact, 100m, TransactionStatus.Failed); // ignored

        var result = await ctx.Reconciliation.RunAsync();

        Assert.Equal(5, result.Processed);
        Assert.Equal(2, result.Matched);
        Assert.Equal(1, result.AmountMismatch);
        Assert.Equal(1, result.Unmatched);
        Assert.Equal(1, result.Duplicate);
    }

    [Fact]
    public async Task Run_does_not_process_the_same_transaction_twice()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 100m);
        await ctx.AddTransactionAsync(customer, order, 100m);

        await ctx.Reconciliation.RunAsync();
        var second = await ctx.Reconciliation.RunAsync();

        Assert.Equal(0, second.Processed);
    }

    [Fact]
    public async Task A_matched_transaction_can_be_reconciled()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 100m);
        var txn = await ctx.AddTransactionAsync(customer, order, 100m);

        var result = await ctx.Reconciliation.ReconcileAsync(txn.Id, userId: 1, notes: null);

        Assert.Equal(ReconciliationStatus.Reconciled, result.Status);
        Assert.NotNull(result.ReconciledAt);
    }

    [Theory]
    [InlineData(TransactionStatus.Failed)]
    [InlineData(TransactionStatus.Pending)]
    public async Task Failed_and_pending_transactions_cannot_be_reconciled(TransactionStatus status)
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 100m);
        var txn = await ctx.AddTransactionAsync(customer, order, 100m, status);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            ctx.Reconciliation.ReconcileAsync(txn.Id, 1, null));
    }

    [Fact]
    public async Task A_transaction_cannot_be_reconciled_twice()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 100m);
        var txn = await ctx.AddTransactionAsync(customer, order, 100m);

        await ctx.Reconciliation.ReconcileAsync(txn.Id, 1, null);

        await Assert.ThrowsAsync<ConflictException>(() => ctx.Reconciliation.ReconcileAsync(txn.Id, 1, null));
    }

    [Fact]
    public async Task An_amount_mismatch_needs_a_note_to_be_reconciled()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 100m);
        var txn = await ctx.AddTransactionAsync(customer, order, 120m);

        await Assert.ThrowsAsync<BusinessRuleException>(() => ctx.Reconciliation.ReconcileAsync(txn.Id, 1, null));

        var result = await ctx.Reconciliation.ReconcileAsync(txn.Id, 1, "Customer added a tip");
        Assert.Equal(ReconciliationStatus.Reconciled, result.Status);
        Assert.Equal(20m, result.Difference);
    }

    [Fact]
    public async Task Unmatched_and_duplicate_payments_cannot_be_reconciled()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 100m);
        await ctx.AddTransactionAsync(customer, order, 100m);
        var duplicate = await ctx.AddTransactionAsync(customer, order, 100m);
        var orphan = await ctx.AddTransactionAsync(customer, null, 40m);

        await Assert.ThrowsAsync<ConflictException>(() => ctx.Reconciliation.ReconcileAsync(duplicate.Id, 1, null));
        await Assert.ThrowsAsync<ConflictException>(() => ctx.Reconciliation.ReconcileAsync(orphan.Id, 1, null));
    }

    [Fact]
    public async Task Linking_an_unmatched_payment_to_an_order_matches_it()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 75m);
        var orphan = await ctx.AddTransactionAsync(customer, null, 75m);
        await ctx.Reconciliation.RunAsync();

        var result = await ctx.Reconciliation.LinkOrderAsync(orphan.Id, order.Id);

        Assert.Equal(ReconciliationStatus.Matched, result.Status);
        Assert.Equal(order.Id, result.OrderId);
        Assert.Equal(OrderStatus.Paid, (await ctx.Db.Orders.FindAsync(order.Id))!.Status);
    }

    [Fact]
    public async Task Summary_counts_each_status()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 100m);
        await ctx.AddTransactionAsync(customer, order, 100m);
        await ctx.AddTransactionAsync(customer, null, 10m);

        var before = await ctx.Reconciliation.GetSummaryAsync();
        Assert.Equal(2, before.AwaitingCheck);

        await ctx.Reconciliation.RunAsync();
        var after = await ctx.Reconciliation.GetSummaryAsync();

        Assert.Equal(0, after.AwaitingCheck);
        Assert.Equal(1, after.Matched);
        Assert.Equal(1, after.Unmatched);
    }
}
