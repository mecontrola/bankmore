using BankMore.Services.Fee.API.Application.Queries;
using BankMore.Services.Fee.API.Controllers.DTOs;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Application.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankMore.Services.Fee.API.Controllers;

/// <summary>
/// Controller for fee operations.
/// </summary>
[ApiController]
[Route("api/v1/fees")]
[Produces("application/json")]
public class FeesController : ControllerBase
{
    private readonly IQueryHandler<GetFeeQuery, GetFeeResult?> _getFeeHandler;

    public FeesController(IQueryHandler<GetFeeQuery, GetFeeResult?> getFeeHandler)
    {
        _getFeeHandler = getFeeHandler;
    }

    /// <summary>
    /// Gets fee details by transfer ID.
    /// </summary>
    [HttpGet("{transferId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(FeeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetFee(
        [FromRoute] Guid transferId,
        CancellationToken cancellationToken)
    {
        var result = await _getFeeHandler.HandleAsync(new GetFeeQuery(transferId), cancellationToken);

        if (result == null)
        {
            return NotFound(new ErrorResponse
            {
                Type = "FEE_NOT_FOUND",
                Message = "Fee not found for the specified transfer",
                Timestamp = DateTime.UtcNow,
                Path = Request.Path,
                CorrelationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString()
            });
        }

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var response = FeeResponse.FromResult(result, baseUrl);

        return Ok(response);
    }
}
