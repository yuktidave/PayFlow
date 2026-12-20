using PayFlow.Api.DTOs;
using PayFlow.Api.Enums;
using PayFlow.Api.Exceptions;

namespace PayFlow.Tests;

public class PaymentServiceTests
{
    [Fact]
    public async Task Successful_payment_marks_order_as_paid()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, 250m);

        var result = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest
        {
            OrderId = order.Id,
            Outcome = SimulatedOutcome.Successful
        });

        Assert.Equal(TransactionStatus.Successful, result.Status);
        Assert.Equal(250m, result.Amount);
        Assert.StartsWith("TXN-", result.ReferenceId);
        Assert.NotNull(result.ProcessedAt);
        Assert.Equal(OrderStatus.Paid, (await ctx.Db.Orders.FindAsync(order.Id))!.Status);
    }

    [Fact]
    public async Task Failed_payment_leaves_order_unpaid_and_records_reason()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer);

        var result = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest
        {
            OrderId = order.Id,
            Outcome = SimulatedOutcome.Failed
        });

        Assert.Equal(TransactionStatus.Failed, result.Status);
        Assert.NotNull(result.FailureReason);
        Assert.Equal(OrderStatus.Unpaid, (await ctx.Db.Orders.FindAsync(order.Id))!.Status);
    }

    [Fact]
    public async Task Pending_payment_leaves_order_unpaid_and_has_no_processed_time()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer);

        var result = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest
        {
            OrderId = order.Id,
            Outcome = SimulatedOutcome.Pending
        });

        Assert.Equal(TransactionStatus.Pending, result.Status);
        Assert.Null(result.ProcessedAt);
        Assert.Equal(OrderStatus.Unpaid, (await ctx.Db.Orders.FindAsync(order.Id))!.Status);
    }

    [Fact]
    public async Task Paying_an_already_paid_order_is_rejected()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, status: OrderStatus.Paid);

        await Assert.ThrowsAsync<ConflictException>(() =>
            ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id }));
    }

    [Fact]
    public async Task Paying_a_cancelled_order_is_rejected()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer, status: OrderStatus.Cancelled);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id }));
    }

    [Fact]
    public async Task A_pending_payment_blocks_a_second_payment_for_the_same_order()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer);

        await ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id, Outcome = SimulatedOutcome.Pending });

        await Assert.ThrowsAsync<ConflictException>(() =>
            ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id, Outcome = SimulatedOutcome.Successful }));
    }

    [Fact]
    public async Task A_failed_payment_can_be_retried_successfully()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer);

        await ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id, Outcome = SimulatedOutcome.Failed });
        var retry = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id, Outcome = SimulatedOutcome.Successful });

        Assert.Equal(TransactionStatus.Successful, retry.Status);
        Assert.Equal(OrderStatus.Paid, (await ctx.Db.Orders.FindAsync(order.Id))!.Status);
    }

    [Fact]
    public async Task Payment_without_an_order_requires_customer_and_amount()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            ctx.Payments.SimulateAsync(new SimulatePaymentRequest { Amount = 50m }));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            ctx.Payments.SimulateAsync(new SimulatePaymentRequest { CustomerId = customer.Id }));
    }

    [Fact]
    public async Task Payment_without_an_order_is_stored_with_no_order_link()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();

        var result = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest
        {
            CustomerId = customer.Id,
            Amount = 75.50m,
            SubmittedOrderRef = "INV-1"
        });

        Assert.Null(result.OrderId);
        Assert.Equal("INV-1", result.SubmittedOrderRef);
        Assert.Equal(75.50m, result.Amount);
    }

    [Fact]
    public async Task Every_transaction_gets_a_unique_reference()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();

        var references = new HashSet<string>();
        for (var i = 0; i < 20; i++)
        {
            var t = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest
            {
                CustomerId = customer.Id,
                Amount = 10m + i
            });
            references.Add(t.ReferenceId);
        }

        Assert.Equal(20, references.Count);
    }

    [Fact]
    public async Task Resolving_a_pending_payment_as_successful_marks_the_order_paid()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer);
        var pending = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id, Outcome = SimulatedOutcome.Pending });

        var resolved = await ctx.Payments.ResolvePendingAsync(pending.Id, TransactionStatus.Successful);

        Assert.Equal(TransactionStatus.Successful, resolved.Status);
        Assert.Equal(OrderStatus.Paid, (await ctx.Db.Orders.FindAsync(order.Id))!.Status);
    }

    [Fact]
    public async Task Only_pending_payments_can_be_resolved()
    {
        var ctx = new TestHarness();
        var customer = await ctx.AddCustomerAsync();
        var order = await ctx.AddOrderAsync(customer);
        var done = await ctx.Payments.SimulateAsync(new SimulatePaymentRequest { OrderId = order.Id, Outcome = SimulatedOutcome.Successful });

        await Assert.ThrowsAsync<ConflictException>(() =>
            ctx.Payments.ResolvePendingAsync(done.Id, TransactionStatus.Failed));
    }
}
