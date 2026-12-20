using PayFlow.Api.DTOs;
using PayFlow.Api.Enums;

namespace PayFlow.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<UserDto> GetCurrentUserAsync(int userId);
}

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> ListAsync(string? search, int page, int pageSize);
    Task<List<CustomerLookupDto>> LookupAsync();
    Task<CustomerDto> GetAsync(int id);
    Task<CustomerDto> CreateAsync(CustomerRequest request);
    Task<CustomerDto> UpdateAsync(int id, CustomerRequest request);
    Task DeleteAsync(int id);
}

public interface IOrderService
{
    Task<PagedResult<OrderDto>> ListAsync(string? search, OrderStatus? status, int? customerId, int page, int pageSize);
    Task<OrderDto> GetAsync(int id);
    Task<OrderDto> CreateAsync(CreateOrderRequest request);
    Task<OrderDto> CancelAsync(int id);
}

public interface IPaymentService
{
    Task<TransactionDto> SimulateAsync(SimulatePaymentRequest request);
    Task<TransactionDto> ResolvePendingAsync(int transactionId, TransactionStatus outcome);
}

public interface ITransactionService
{
    Task<PagedResult<TransactionDto>> ListAsync(string? search, TransactionStatus? status, DateTime? from, DateTime? to,
        int? customerId, int page, int pageSize);
    Task<TransactionDto> GetAsync(int id);
}

public interface IReconciliationService
{
    Task<ReconciliationSummaryDto> GetSummaryAsync();
    Task<PagedResult<ReconciliationDto>> ListAsync(ReconciliationStatus? status, string? search, int page, int pageSize);
    Task<ReconciliationRunResultDto> RunAsync();
    Task<ReconciliationDto> ReconcileAsync(int transactionId, int userId, string? notes);
    Task<ReconciliationDto> LinkOrderAsync(int transactionId, int orderId);
}

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync();
    Task<List<RevenuePointDto>> GetRevenueAsync(int days);
    Task<List<StatusCountDto>> GetStatusDistributionAsync();
}
