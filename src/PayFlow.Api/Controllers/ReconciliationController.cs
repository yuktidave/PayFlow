using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.DTOs;
using PayFlow.Api.Enums;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

public class ReconciliationController : ApiControllerBase
{
    private readonly IReconciliationService _reconciliation;

    public ReconciliationController(IReconciliationService reconciliation) => _reconciliation = reconciliation;

    [HttpGet("summary")]
    public async Task<ActionResult<ReconciliationSummaryDto>> Summary() => Ok(await _reconciliation.GetSummaryAsync());

    [HttpGet]
    public async Task<ActionResult<PagedResult<ReconciliationDto>>> List(
        [FromQuery] ReconciliationStatus? status, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        Ok(await _reconciliation.ListAsync(status, search, page, pageSize));

    /// <summary>Checks all successful transactions that have not been checked yet.</summary>
    [HttpPost("run")]
    public async Task<ActionResult<ReconciliationRunResultDto>> Run() => Ok(await _reconciliation.RunAsync());

    [HttpPost("{transactionId:int}/reconcile")]
    public async Task<ActionResult<ReconciliationDto>> Reconcile(int transactionId, ReconcileRequest request) =>
        Ok(await _reconciliation.ReconcileAsync(transactionId, CurrentUserId, request.Notes));

    [HttpPost("{transactionId:int}/link-order")]
    public async Task<ActionResult<ReconciliationDto>> LinkOrder(int transactionId, LinkOrderRequest request) =>
        Ok(await _reconciliation.LinkOrderAsync(transactionId, request.OrderId));
}
