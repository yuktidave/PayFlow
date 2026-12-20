using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PayFlow.Api.Entities;

namespace PayFlow.Api.Data;

public class PayFlowDbContext : DbContext
{
    public PayFlowDbContext(DbContextOptions<PayFlowDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Reconciliation> Reconciliations => Set<Reconciliation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Customer>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20);
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Order>(e =>
        {
            e.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Description).HasMaxLength(250);
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.CustomerId);
            e.HasOne(x => x.Customer).WithMany(c => c.Orders)
                .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Transaction>(e =>
        {
            e.Property(x => x.ReferenceId).HasMaxLength(40).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.SubmittedOrderRef).HasMaxLength(30);
            e.Property(x => x.FailureReason).HasMaxLength(200);
            e.HasIndex(x => x.ReferenceId).IsUnique();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.OrderId);
            e.HasOne(x => x.Order).WithMany(o => o.Transactions)
                .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer).WithMany(c => c.Transactions)
                .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Reconciliation>(e =>
        {
            e.Property(x => x.ExpectedAmount).HasPrecision(18, 2);
            e.Property(x => x.ReceivedAmount).HasPrecision(18, 2);
            e.Property(x => x.Notes).HasMaxLength(250);
            e.HasIndex(x => x.Status);
            // One reconciliation record per transaction (also creates a unique index).
            e.HasOne(x => x.Transaction).WithOne(t => t.Reconciliation)
                .HasForeignKey<Reconciliation>(x => x.TransactionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Order).WithMany()
                .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReconciledByUser).WithMany(u => u.Reconciliations)
                .HasForeignKey(x => x.ReconciledByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        // SQL Server returns DateTime with Kind=Unspecified. Marking every value as UTC makes
        // the JSON output end in "Z", so browsers convert to the viewer's local time correctly.
        var utc = new ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        var utcNullable = new ValueConverter<DateTime?, DateTime?>(
            v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        foreach (var property in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
        {
            if (property.ClrType == typeof(DateTime)) property.SetValueConverter(utc);
            else if (property.ClrType == typeof(DateTime?)) property.SetValueConverter(utcNullable);
        }
    }
}
