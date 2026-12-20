using System.ComponentModel.DataAnnotations;
using PayFlow.Api.Enums;

namespace PayFlow.Api.DTOs;

public class ReconciliationDto
{
    public int Id { get; set; }
    public int TransactionId { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? SubmittedOrderRef { get; set; }
    public decimal? ExpectedAmount { get; set; }
    public decimal ReceivedAmount { get; set; }
    public decimal? Difference { get; set; }
    public ReconciliationStatus Status { get; set; }
    public string? Notes { get; set; }
    public string? ReconciledBy { get; set; }
    public DateTime? ReconciledAt { get; set; }
}

public class ReconcileRequest
{
    [StringLength(250)]
    public string? Notes { get; set; }
}

public class LinkOrderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Select an order.")]
    public int OrderId { get; set; }
}

public class ReconciliationSummaryDto
{
    public int Matched { get; set; }
    public int AmountMismatch { get; set; }
    public int Unmatched { get; set; }
    public int Duplicate { get; set; }
    public int Reconciled { get; set; }

    /// <summary>Successful transactions that have not been checked yet.</summary>
    public int AwaitingCheck { get; set; }
}

public class ReconciliationRunResultDto
{
    public int Processed { get; set; }
    public int Matched { get; set; }
    public int AmountMismatch { get; set; }
    public int Unmatched { get; set; }
    public int Duplicate { get; set; }
}
