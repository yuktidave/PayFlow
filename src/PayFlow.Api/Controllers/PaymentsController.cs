using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.DTOs;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

public class PaymentsController : ApiControllerBase
{
    private readonly IPaymentService _payments;

    public PaymentsController(IPaymentService payments) => _payments = payments;

    /// <summary>Simulates a payment. No real money moves.</summary>
    [HttpPost("simulate")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TransactionDto>> Simulate(SimulatePaymentRequest request)
    {
        var transaction = await _payments.SimulateAsync(request);
        return Created($"/api/transactions/{transaction.Id}", transaction);
    }

    /// <summary>Settles a pending transaction as Successful or Failed.</summary>
    [HttpPost("{transactionId:int}/resolve")]
    public async Task<ActionResult<TransactionDto>> Resolve(int transactionId, ResolvePaymentRequest request) =>
        Ok(await _payments.ResolvePendingAsync(transactionId, request.Outcome));
}
