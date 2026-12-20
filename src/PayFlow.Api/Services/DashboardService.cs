using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.DTOs;
using PayFlow.Api.Enums;

namespace PayFlow.Api.Services;

public class DashboardService : IDashboardService
{
    private readonly PayFlowDbContext _db;
    private readonly ITransactionService _transactions;

    public DashboardService(PayFlowDbContext db, ITransactionService transactions)
    {
        _db = db;
        _transactions = transactions;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        var byStatus = await GetStatusDistributionAsync();

        int CountOf(TransactionStatus s) => byStatus.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        var recent = await _transactions.ListAsync(null, null, null, null, null, 1, 8);

        return new DashboardSummaryDto
        {
            TotalTransactions = byStatus.Sum(x => x.Count),
            SuccessfulTransactions = CountOf(TransactionStatus.Successful),
            FailedTransactions = CountOf(TransactionStatus.Failed),
            PendingTransactions = CountOf(TransactionStatus.Pending),
            TotalSuccessfulAmount = byStatus.FirstOrDefault(x => x.Status == TransactionStatus.Successful)?.Amount ?? 0m,
            TotalCustomers = await _db.Customers.CountAsync(),
            UnpaidOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Unpaid),
            NeedsReconciliation = await _db.Transactions.CountAsync(t =>
                                      t.Status == TransactionStatus.Successful && t.Reconciliation == null)
                                  + await _db.Reconciliations.CountAsync(r =>
                                      r.Status != ReconciliationStatus.Reconciled),
            RecentTransactions = recent.Items
        };
    }

    /// <summary>Revenue per day for the last N days; days without sales are returned as zero.</summary>
    public async Task<List<RevenuePointDto>> GetRevenueAsync(int days)
    {
        days = Math.Clamp(days, 1, 90);
        var start = DateTime.UtcNow.Date.AddDays(-(days - 1));

        var rows = await _db.Transactions.AsNoTracking()
            .Where(t => t.Status == TransactionStatus.Successful && t.CreatedAt >= start)
            .GroupBy(t => t.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Revenue = g.Sum(t => t.Amount), Count = g.Count() })
            .ToListAsync();

        var lookup = rows.ToDictionary(r => r.Day.Date);

        return Enumerable.Range(0, days).Select(i =>
        {
            var day = start.AddDays(i);
            lookup.TryGetValue(day, out var row);
            return new RevenuePointDto
            {
                Date = day.ToString("yyyy-MM-dd"),
                Revenue = row?.Revenue ?? 0m,
                Count = row?.Count ?? 0
            };
        }).ToList();
    }

    public async Task<List<StatusCountDto>> GetStatusDistributionAsync()
    {
        var rows = await _db.Transactions.AsNoTracking()
            .GroupBy(t => t.Status)
            .Select(g => new StatusCountDto { Status = g.Key, Count = g.Count(), Amount = g.Sum(t => t.Amount) })
            .ToListAsync();

        // Always return all three statuses so the chart legend is stable.
        return Enum.GetValues<TransactionStatus>()
            .Select(s => rows.FirstOrDefault(r => r.Status == s) ?? new StatusCountDto { Status = s })
            .ToList();
    }
}
