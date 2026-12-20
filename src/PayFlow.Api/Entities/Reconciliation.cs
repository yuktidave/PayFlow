using PayFlow.Api.Enums;

namespace PayFlow.Api.Entities;

public class Reconciliation
{
    public int Id { get; set; }
    public int TransactionId { get; set; }
    public int? OrderId { get; set; }

    public decimal? ExpectedAmount { get; set; }
    public decimal ReceivedAmount { get; set; }

    public ReconciliationStatus Status { get; set; }
    public string? Notes { get; set; }

    public int? ReconciledByUserId { get; set; }
    public DateTime? ReconciledAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public Transaction Transaction { get; set; } = null!;
    public Order? Order { get; set; }
    public User? ReconciledByUser { get; set; }
}
