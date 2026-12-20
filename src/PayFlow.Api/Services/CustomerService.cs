using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PayFlow.Api.Data;
using PayFlow.Api.DTOs;
using PayFlow.Api.Entities;
using PayFlow.Api.Enums;
using PayFlow.Api.Exceptions;

namespace PayFlow.Api.Services;

public class CustomerService : ICustomerService
{
    private readonly PayFlowDbContext _db;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(PayFlowDbContext db, ILogger<CustomerService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // One projection used everywhere, so EF builds a single SQL query with sub-selects for the counts.
    private static readonly Expression<Func<Customer, CustomerDto>> ToDto = c => new CustomerDto
    {
        Id = c.Id,
        FullName = c.FullName,
        Email = c.Email,
        Phone = c.Phone,
        CreatedAt = c.CreatedAt,
        OrderCount = c.Orders.Count(),
        TotalPaid = c.Transactions.Where(t => t.Status == TransactionStatus.Successful).Sum(t => t.Amount)
    };

    public async Task<PagedResult<CustomerDto>> ListAsync(string? search, int page, int pageSize)
    {
        var query = _db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.FullName.Contains(term) || c.Email.Contains(term) ||
                                     (c.Phone != null && c.Phone.Contains(term)));
        }

        return await PagedResult<CustomerDto>.CreateAsync(query.OrderBy(c => c.FullName).Select(ToDto), page, pageSize);
    }

    public Task<List<CustomerLookupDto>> LookupAsync() =>
        _db.Customers.AsNoTracking().OrderBy(c => c.FullName)
            .Select(c => new CustomerLookupDto { Id = c.Id, FullName = c.FullName, Email = c.Email })
            .ToListAsync();

    public async Task<CustomerDto> GetAsync(int id) =>
        await _db.Customers.AsNoTracking().Where(c => c.Id == id).Select(ToDto).FirstOrDefaultAsync()
        ?? throw new NotFoundException($"Customer {id} was not found.");

    public async Task<CustomerDto> CreateAsync(CustomerRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Customers.AnyAsync(c => c.Email == email))
            throw new ConflictException("A customer with this email already exists.");

        var customer = new Customer
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Customer {CustomerId} created", customer.Id);
        return await GetAsync(customer.Id);
    }

    public async Task<CustomerDto> UpdateAsync(int id, CustomerRequest request)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id)
                       ?? throw new NotFoundException($"Customer {id} was not found.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Customers.AnyAsync(c => c.Email == email && c.Id != id))
            throw new ConflictException("Another customer already uses this email.");

        customer.FullName = request.FullName.Trim();
        customer.Email = email;
        customer.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        await _db.SaveChangesAsync();

        _logger.LogInformation("Customer {CustomerId} updated", id);
        return await GetAsync(id);
    }

    public async Task DeleteAsync(int id)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id)
                       ?? throw new NotFoundException($"Customer {id} was not found.");

        // Business rule: financial history must never disappear.
        var hasHistory = await _db.Orders.AnyAsync(o => o.CustomerId == id) ||
                         await _db.Transactions.AnyAsync(t => t.CustomerId == id);
        if (hasHistory)
            throw new ConflictException("This customer has orders or transactions and cannot be deleted.");

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Customer {CustomerId} deleted", id);
    }
}
