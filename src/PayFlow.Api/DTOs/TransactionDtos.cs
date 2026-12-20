using PayFlow.Api.Enums;

namespace PayFlow.Api.DTOs;

public class TransactionDto
{
    public int Id { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public decimal? OrderAmount { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public TransactionStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? SubmittedOrderRef { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public ReconciliationStatus? ReconciliationStatus { get; set; }
}
