using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.DTOs;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

public class CustomersController : ApiControllerBase
{
    private readonly ICustomerService _customers;

    public CustomersController(ICustomerService customers) => _customers = customers;

    [HttpGet]
    public async Task<ActionResult<PagedResult<CustomerDto>>> List(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        Ok(await _customers.ListAsync(search, page, pageSize));

    /// <summary>Small id + name list for dropdowns.</summary>
    [HttpGet("lookup")]
    public async Task<ActionResult<List<CustomerLookupDto>>> Lookup() => Ok(await _customers.LookupAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerDto>> Get(int id) => Ok(await _customers.GetAsync(id));

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(CustomerRequest request)
    {
        var created = await _customers.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerDto>> Update(int id, CustomerRequest request) =>
        Ok(await _customers.UpdateAsync(id, request));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _customers.DeleteAsync(id);
        return NoContent();
    }
}
