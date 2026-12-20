using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.DTOs;
using PayFlow.Api.Entities;
using PayFlow.Api.Enums;
using PayFlow.Api.Exceptions;

namespace PayFlow.Api.Services;

public class OrderService : IOrderService
{
    private readonly PayFlowDbContext _db;
    private readonly ILogger<OrderService> _logger;

    public OrderService(PayFlowDbContext db, ILogger<OrderService> logger)
    {
        _db = db;
        _logger = logger;
    }

    private static IQueryable<OrderDto> Project(IQueryable<Order> query) =>
        query.Select(o => new OrderDto
        {
            Id = o.Id,
            OrderNumber = o.OrderNumber,
            CustomerId = o.CustomerId,
            CustomerName = o.Customer.FullName,
            Amount = o.Amount,
            Status = o.Status,
            Description = o.Description,
            CreatedAt = o.CreatedAt
        });

    public async Task<PagedResult<OrderDto>> ListAsync(string? search, OrderStatus? status, int? customerId, int page, int pageSize)
    {
        var query = _db.Orders.AsNoTracking();

        if (status.HasValue) query = query.Where(o => o.Status == status.Value);
        if (customerId.HasValue) query = query.Where(o => o.CustomerId == customerId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(o => o.OrderNumber.Contains(term) || o.Customer.FullName.Contains(term));
        }

        return await PagedResult<OrderDto>.CreateAsync(Project(query.OrderByDescending(o => o.CreatedAt)), page, pageSize);
    }

    public async Task<OrderDto> GetAsync(int id) =>
        await Project(_db.Orders.AsNoTracking().Where(o => o.Id == id)).FirstOrDefaultAsync()
        ?? throw new NotFoundException($"Order {id} was not found.");

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == request.CustomerId))
            throw new NotFoundException($"Customer {request.CustomerId} was not found.");

        var order = new Order
        {
            OrderNumber = await GenerateOrderNumberAsync(),
            CustomerId = request.CustomerId,
            Amount = decimal.Round(request.Amount, 2),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Status = OrderStatus.Unpaid,
            CreatedAt = DateTime.UtcNow
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Order {OrderNumber} created for customer {CustomerId}", order.OrderNumber, order.CustomerId);
        return await GetAsync(order.Id);
    }

    public async Task<OrderDto> CancelAsync(int id)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id)
                    ?? throw new NotFoundException($"Order {id} was not found.");

        if (order.Status != OrderStatus.Unpaid)
            throw new ConflictException($"Only unpaid orders can be cancelled. This order is {order.Status}.");

        if (await _db.Transactions.AnyAsync(t => t.OrderId == id && t.Status == TransactionStatus.Pending))
            throw new ConflictException("This order has a pending payment. Resolve it before cancelling.");

        order.Status = OrderStatus.Cancelled;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Order {OrderNumber} cancelled", order.OrderNumber);
        return await GetAsync(id);
    }

    /// <summary>Format ORD-yyyyMMdd-0001. The unique index on OrderNumber is the final safety net.</summary>
    private async Task<string> GenerateOrderNumberAsync()
    {
        var prefix = $"ORD-{DateTime.UtcNow:yyyyMMdd}-";
        var count = await _db.Orders.CountAsync(o => o.OrderNumber.StartsWith(prefix));

        string number;
        do
        {
            count++;
            number = $"{prefix}{count:D4}";
        } while (await _db.Orders.AnyAsync(o => o.OrderNumber == number));

        return number;
    }
}
