using BankMore.Services.Transfer.API.Application.Commands;
using BankMore.Services.Transfer.API.Application.Queries;
using BankMore.Services.Transfer.API.Controllers.DTOs;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankMore.Services.Transfer.API.Controllers;

/// <summary>
/// Controller for transfer operations.
/// </summary>
[ApiController]
[Route("api/v1/transfers")]
[Produces("application/json")]
public class TransfersController : ControllerBase
{
    private readonly ICommandHandler<CreateTransferCommand, CreateTransferResult> _createHandler;
    private readonly IQueryHandler<GetTransferQuery, GetTransferResult?> _getHandler;

    public TransfersController(
        ICommandHandler<CreateTransferCommand, CreateTransferResult> createHandler,
        IQueryHandler<GetTransferQuery, GetTransferResult?> getHandler)
    {
        _createHandler = createHandler;
        _getHandler = getHandler;
    }

    /// <summary>
    /// Creates a new transfer between accounts.
    /// </summary>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(TransferResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateTransfer(
        [FromBody] CreateTransferRequest request,
        CancellationToken cancellationToken)
    {
        // Validate idempotency key header
        if (!Request.Headers.TryGetValue("X-Idempotency-Key", out var idempotencyKey) || 
            string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new ErrorResponse
            {
                Type = "MISSING_IDEMPOTENCY_KEY",
                Message = "X-Idempotency-Key header is required",
                Timestamp = DateTime.UtcNow,
                Path = Request.Path,
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString()
            });
        }

        // Extract source account from JWT claims
        var accountIdClaim = User.FindFirst("account_id")?.Value;
        if (string.IsNullOrEmpty(accountIdClaim) || !Guid.TryParse(accountIdClaim, out var sourceAccountId))
        {
            return Unauthorized(new ErrorResponse
            {
                Type = "UNAUTHORIZED",
                Message = "Invalid or missing account_id claim in token",
                Timestamp = DateTime.UtcNow,
                Path = Request.Path,
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString()
            });
        }

        var command = new CreateTransferCommand(
            sourceAccountId,
            request.DestinationAccountNumber,
            request.Amount,
            request.RequestId,
            request.Description);

        var result = await _createHandler.HandleAsync(command, cancellationToken);

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var response = TransferResponse.FromResult(result, baseUrl);

        return CreatedAtAction(nameof(GetTransfer), new { id = result.Id }, response);
    }

    /// <summary>
    /// Gets a transfer by ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(TransferResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransfer(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var query = new GetTransferQuery(id);
        var result = await _getHandler.HandleAsync(query, cancellationToken);

        if (result == null)
        {
            return NotFound(new ErrorResponse
            {
                Type = "NOT_FOUND",
                Message = $"Transfer with ID {id} not found",
                Timestamp = DateTime.UtcNow,
                Path = Request.Path,
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString()
            });
        }

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var response = TransferResponse.FromQueryResult(result, baseUrl);

        return Ok(response);
    }
}
