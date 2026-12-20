using PayFlow.Api.Enums;

namespace PayFlow.Api.DTOs;

public class DashboardSummaryDto
{
    public int TotalTransactions { get; set; }
    public int SuccessfulTransactions { get; set; }
    public int FailedTransactions { get; set; }
    public int PendingTransactions { get; set; }
    public decimal TotalSuccessfulAmount { get; set; }
    public int TotalCustomers { get; set; }
    public int UnpaidOrders { get; set; }
    public int NeedsReconciliation { get; set; }
    public List<TransactionDto> RecentTransactions { get; set; } = new();
}

public class RevenuePointDto
{
    /// <summary>Calendar day as yyyy-MM-dd.</summary>
    public string Date { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int Count { get; set; }
}

public class StatusCountDto
{
    public TransactionStatus Status { get; set; }
    public int Count { get; set; }
    public decimal Amount { get; set; }
}
