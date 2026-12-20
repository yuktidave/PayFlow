using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.DTOs;
using PayFlow.Api.Enums;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

public class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders) => _orders = orders;

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderDto>>> List(
        [FromQuery] string? search, [FromQuery] OrderStatus? status, [FromQuery] int? customerId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        Ok(await _orders.ListAsync(search, status, customerId, page, pageSize));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> Get(int id) => Ok(await _orders.GetAsync(id));

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request)
    {
        var created = await _orders.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<OrderDto>> Cancel(int id) => Ok(await _orders.CancelAsync(id));
}
