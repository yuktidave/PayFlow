using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.DTOs;
using PayFlow.Api.Entities;
using PayFlow.Api.Enums;
using PayFlow.Api.Exceptions;

namespace PayFlow.Api.Services;

public class TransactionService : ITransactionService
{
    private readonly PayFlowDbContext _db;

    public TransactionService(PayFlowDbContext db) => _db = db;

    private static IQueryable<TransactionDto> Project(IQueryable<Transaction> query) =>
        query.Select(t => new TransactionDto
        {
            Id = t.Id,
            ReferenceId = t.ReferenceId,
            OrderId = t.OrderId,
            OrderNumber = t.Order != null ? t.Order.OrderNumber : null,
            OrderAmount = t.Order != null ? (decimal?)t.Order.Amount : null,
            CustomerId = t.CustomerId,
            CustomerName = t.Customer.FullName,
            Amount = t.Amount,
            Status = t.Status,
            PaymentMethod = t.PaymentMethod,
            SubmittedOrderRef = t.SubmittedOrderRef,
            FailureReason = t.FailureReason,
            CreatedAt = t.CreatedAt,
            ProcessedAt = t.ProcessedAt,
            ReconciliationStatus = t.Reconciliation != null ? (ReconciliationStatus?)t.Reconciliation.Status : null
        });

    public async Task<PagedResult<TransactionDto>> ListAsync(string? search, TransactionStatus? status, DateTime? from,
        DateTime? to, int? customerId, int page, int pageSize)
    {
        var query = _db.Transactions.AsNoTracking();

        if (customerId.HasValue) query = query.Where(t => t.CustomerId == customerId.Value);
        if (status.HasValue) query = query.Where(t => t.Status == status.Value);
        if (from.HasValue)
        {
            var start = from.Value.Date;
            query = query.Where(t => t.CreatedAt >= start);
        }
        if (to.HasValue)
        {
            var endExclusive = to.Value.Date.AddDays(1); // "to" is inclusive of the whole day
            query = query.Where(t => t.CreatedAt < endExclusive);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var isNumeric = int.TryParse(term, out var numericId);
            query = query.Where(t =>
                t.ReferenceId.Contains(term) ||
                (isNumeric && t.Id == numericId) ||
                (t.Order != null && t.Order.OrderNumber.Contains(term)) ||
                t.Customer.FullName.Contains(term));
        }

        return await PagedResult<TransactionDto>.CreateAsync(Project(query.OrderByDescending(t => t.CreatedAt)), page, pageSize);
    }

    public async Task<TransactionDto> GetAsync(int id) =>
        await Project(_db.Transactions.AsNoTracking().Where(t => t.Id == id)).FirstOrDefaultAsync()
        ?? throw new NotFoundException($"Transaction {id} was not found.");
}
