using PayFlow.Api.Enums;

namespace PayFlow.Api.Entities;

public class Transaction
{
    public int Id { get; set; }
    public string ReferenceId { get; set; } = string.Empty;

    /// <summary>Null when a payment arrives without a usable order reference.</summary>
    public int? OrderId { get; set; }
    public int CustomerId { get; set; }

    public decimal Amount { get; set; }
    public TransactionStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>The order reference the payer typed, which may be wrong or missing.</summary>
    public string? SubmittedOrderRef { get; set; }
    public string? FailureReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public Order? Order { get; set; }
    public Customer Customer { get; set; } = null!;
    public Reconciliation? Reconciliation { get; set; }
}
