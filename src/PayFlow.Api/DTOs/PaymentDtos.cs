using System.ComponentModel.DataAnnotations;
using PayFlow.Api.Enums;

namespace PayFlow.Api.DTOs;

/// <summary>
/// Two modes: pay an existing order (OrderId set), or record an incoming payment
/// with no order (CustomerId + Amount required).
/// </summary>
public class SimulatePaymentRequest
{
    public int? OrderId { get; set; }
    public int? CustomerId { get; set; }

    [Range(typeof(decimal), "0.01", "99999999.99", ErrorMessage = "Amount must be greater than zero.")]
    public decimal? Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Card;
    public SimulatedOutcome Outcome { get; set; } = SimulatedOutcome.Successful;

    [StringLength(30)]
    public string? SubmittedOrderRef { get; set; }
}

public class ResolvePaymentRequest
{
    /// <summary>Must be Successful or Failed.</summary>
    public TransactionStatus Outcome { get; set; }
}
