using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.DTOs;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

public class DashboardController : ApiControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard) => _dashboard = dashboard;

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary() => Ok(await _dashboard.GetSummaryAsync());

    [HttpGet("revenue")]
    public async Task<ActionResult<List<RevenuePointDto>>> Revenue([FromQuery] int days = 14) =>
        Ok(await _dashboard.GetRevenueAsync(days));

    [HttpGet("status-distribution")]
    public async Task<ActionResult<List<StatusCountDto>>> StatusDistribution() =>
        Ok(await _dashboard.GetStatusDistributionAsync());
}
