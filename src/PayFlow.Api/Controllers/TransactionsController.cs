using Microsoft.AspNetCore.Mvc;
using PayFlow.Api.DTOs;
using PayFlow.Api.Enums;
using PayFlow.Api.Services;

namespace PayFlow.Api.Controllers;

public class TransactionsController : ApiControllerBase
{
    private readonly ITransactionService _transactions;

    public TransactionsController(ITransactionService transactions) => _transactions = transactions;

    [HttpGet]
    public async Task<ActionResult<PagedResult<TransactionDto>>> List(
        [FromQuery] string? search, [FromQuery] TransactionStatus? status,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? customerId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10) =>
        Ok(await _transactions.ListAsync(search, status, from, to, customerId, page, pageSize));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransactionDto>> Get(int id) => Ok(await _transactions.GetAsync(id));
}
