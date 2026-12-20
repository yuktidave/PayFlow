using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Entities;
using PayFlow.Api.Enums;
using PayFlow.Api.Security;
using PayFlow.Api.Services;

namespace PayFlow.Api.Data;

/// <summary>
/// Creates a demo user plus realistic customers, orders and transactions the first time the app runs.
/// The data deliberately includes every case reconciliation must handle: exact matches,
/// amount mismatches, duplicates, unmatched payments, failed and pending payments.
/// </summary>
public static class DbSeeder
{
    public const string DemoEmail = "demo@payflow.test";
    public const string DemoPassword = "Demo@1234";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<PayFlowDbContext>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        var admin = await db.Users.FirstOrDefaultAsync(u => u.Email == DemoEmail);
        if (admin is null)
        {
            admin = new User
            {
                FullName = "Demo Owner",
                Email = DemoEmail,
                PasswordHash = PasswordHasher.Hash(DemoPassword),
                CreatedAt = DateTime.UtcNow
            };
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }

        if (await db.Customers.AnyAsync()) return;

        var rnd = new Random(42); // fixed seed: the demo data looks the same on every machine
        var now = DateTime.UtcNow;

        var customers = new List<Customer>
        {
            NewCustomer("Bluebird Bakery", "orders@bluebirdbakery.example.com", "+1 555 0101", now, rnd),
            NewCustomer("Harbor & Pine Coffee", "accounts@harborpine.example.com", "+1 555 0102", now, rnd),
            NewCustomer("Marlowe Florists", "hello@marlowe.example.com", "+1 555 0103", now, rnd),
            NewCustomer("Ridgeway Bike Co.", "billing@ridgewaybikes.example.com", "+1 555 0104", now, rnd),
            NewCustomer("Sunrise Yoga Studio", "studio@sunriseyoga.example.com", "+1 555 0105", now, rnd),
            NewCustomer("Copperfield Books", "shop@copperfieldbooks.example.com", "+1 555 0106", now, rnd),
            NewCustomer("Northgate Print Works", "finance@northgateprint.example.com", "+1 555 0107", now, rnd),
            NewCustomer("Lantern Street Kitchen", "ap@lanternstreet.example.com", "+1 555 0108", now, rnd),
            NewCustomer("Alder Veterinary Clinic", "reception@aldervet.example.com", "+1 555 0109", now, rnd),
            NewCustomer("Tidewater Surf Shop", "pay@tidewatersurf.example.com", "+1 555 0110", now, rnd),
            NewCustomer("Quill & Ink Stationers", "orders@quillink.example.com", null, now, rnd),
            NewCustomer("Fernhill Garden Centre", "office@fernhill.example.com", "+1 555 0112", now, rnd)
        };
        db.Customers.AddRange(customers);

        var descriptions = new[]
        {
            "Monthly wholesale supply", "Catering order", "Equipment service plan", "Bulk stock order",
            "Event setup package", "Quarterly subscription", "Custom print run", "Delivery and installation"
        };

        // Each scenario exercises a different reconciliation path.
        var scenarios = new[]
        {
            "ok", "ok", "overpaid", "ok", "failed_then_paid", "ok", "pending", "ok", "duplicate",
            "unpaid", "ok", "failed", "ok", "cancelled", "ok", "ok", "underpaid", "ok"
        };

        var orders = new List<Order>();
        var transactions = new List<Transaction>();
        var perDayCounter = new Dictionary<string, int>();

        for (var i = 0; i < 36; i++)
        {
            var customer = customers[rnd.Next(customers.Count)];
            var created = now.Date.AddDays(-rnd.Next(0, 30)).AddHours(rnd.Next(8, 19)).AddMinutes(rnd.Next(0, 60));
            if (created > now) created = now.AddMinutes(-rnd.Next(5, 90));

            var dayKey = created.ToString("yyyyMMdd");
            perDayCounter[dayKey] = perDayCounter.GetValueOrDefault(dayKey) + 1;

            var amount = Math.Round(rnd.Next(2500, 180000) / 100m, 2);
            var order = new Order
            {
                OrderNumber = $"ORD-{dayKey}-{perDayCounter[dayKey]:D4}",
                Customer = customer,
                Amount = amount,
                Status = OrderStatus.Unpaid,
                Description = descriptions[rnd.Next(descriptions.Length)],
                CreatedAt = created
            };
            orders.Add(order);

            Transaction Txn(decimal value, TransactionStatus status, int minutesAfterOrder) =>
                NewTransaction(order, customer, value, status, Earlier(created.AddMinutes(minutesAfterOrder), now), rnd);

            switch (scenarios[i % scenarios.Length])
            {
                case "ok":
                    transactions.Add(Txn(amount, TransactionStatus.Successful, rnd.Next(5, 240)));
                    order.Status = OrderStatus.Paid;
                    break;
                case "overpaid":
                    transactions.Add(Txn(amount + 15m, TransactionStatus.Successful, rnd.Next(5, 240)));
                    order.Status = OrderStatus.Paid;
                    break;
                case "underpaid":
                    transactions.Add(Txn(Math.Max(1m, amount - 10m), TransactionStatus.Successful, rnd.Next(5, 240)));
                    order.Status = OrderStatus.Paid;
                    break;
                case "failed_then_paid":
                    transactions.Add(Txn(amount, TransactionStatus.Failed, 10));
                    transactions.Add(Txn(amount, TransactionStatus.Successful, 55));
                    order.Status = OrderStatus.Paid;
                    break;
                case "pending":
                    transactions.Add(Txn(amount, TransactionStatus.Pending, rnd.Next(5, 120)));
                    break;
                case "failed":
                    transactions.Add(Txn(amount, TransactionStatus.Failed, rnd.Next(5, 120)));
                    break;
                case "duplicate":
                    transactions.Add(Txn(amount, TransactionStatus.Successful, 30));
                    transactions.Add(Txn(amount, TransactionStatus.Successful, 95));
                    order.Status = OrderStatus.Paid;
                    break;
                case "cancelled":
                    order.Status = OrderStatus.Cancelled;
                    break;
                // "unpaid": nothing to add
            }
        }
        db.Orders.AddRange(orders);

        // Payments that arrived with a missing or wrong order reference.
        var wrongRefs = new string?[] { "ORD-0000-0000", null, "INV-7781", "order twelve" };
        foreach (var submitted in wrongRefs)
        {
            var customer = customers[rnd.Next(customers.Count)];
            var when = now.AddDays(-rnd.Next(0, 10)).AddMinutes(-rnd.Next(10, 600));
            var t = NewTransaction(null, customer, Math.Round(rnd.Next(3000, 90000) / 100m, 2),
                TransactionStatus.Successful, when, rnd);
            t.SubmittedOrderRef = submitted;
            transactions.Add(t);
        }
        db.Transactions.AddRange(transactions);
        await db.SaveChangesAsync();

        // Run reconciliation, then sign off roughly two thirds of the clean matches.
        var reconciliation = services.GetRequiredService<IReconciliationService>();
        await reconciliation.RunAsync();

        var matched = await db.Reconciliations
            .Where(r => r.Status == ReconciliationStatus.Matched)
            .OrderBy(r => r.Id).ToListAsync();
        for (var i = 0; i < matched.Count; i++)
        {
            if (i % 3 == 2) continue; // leave some for the demo
            await reconciliation.ReconcileAsync(matched[i].TransactionId, admin.Id, "Verified against bank statement");
        }

        logger.LogInformation("Seeded {Customers} customers, {Orders} orders and {Transactions} transactions",
            customers.Count, orders.Count, transactions.Count);
    }

    private static Customer NewCustomer(string name, string email, string? phone, DateTime now, Random rnd) => new()
    {
        FullName = name,
        Email = email,
        Phone = phone,
        CreatedAt = now.AddDays(-rnd.Next(30, 120))
    };

    private static Transaction NewTransaction(Order? order, Customer customer, decimal amount,
        TransactionStatus status, DateTime when, Random rnd) => new()
    {
        ReferenceId = $"TXN-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}",
        Order = order,
        Customer = customer,
        Amount = amount,
        Status = status,
        PaymentMethod = (PaymentMethod)rnd.Next(0, 3),
        FailureReason = status == TransactionStatus.Failed ? "Card declined by issuer" : null,
        CreatedAt = when,
        ProcessedAt = status == TransactionStatus.Pending ? null : when.AddSeconds(rnd.Next(2, 40))
    };

    private static DateTime Earlier(DateTime value, DateTime limit) => value < limit ? value : limit;
}
