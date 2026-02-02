using BankMore.Shared.Application.Responses;
using BankMore.Shared.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Threading.Tasks;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Middleware that handles exceptions and returns standardized error responses.
/// Catches DomainException, ValidationException, and unexpected exceptions,
/// returning appropriate HTTP status codes and error details.
/// </summary>
/// <remarks>
/// Implements Requirements 2.2, 14.1, 14.3:
/// - WHEN an unhandled exception occurs, THE Exception_Middleware SHALL catch it, 
///   log the error with correlation ID, and return a standardized error response.
/// - WHEN an error occurs, THE System SHALL return a standardized error response 
///   with type, message, details, timestamp, path, and correlation ID.
/// - WHEN validation fails, THE System SHALL return status 400 with field-level error details.
/// </remarks>
/// <param name="next">The next middleware in the pipeline.</param>
public class ExceptionHandlingMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Processes the HTTP request and catches any exceptions, converting them to standardized error responses.
    /// </summary>
    /// <param name="context">The HTTP context for the current request.</param>
    /// <param name="logger">The logger instance for logging exception details.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context, ILogger<ExceptionHandlingMiddleware> logger)
    {
        try
        {
            await _next(context);
        }
        catch (DomainException ex)
        {
            await HandleDomainExceptionAsync(context, ex, logger);
        }
        catch (ValidationException ex)
        {
            await HandleValidationExceptionAsync(context, ex, logger);
        }
        catch (Exception ex)
        {
            await HandleUnexpectedExceptionAsync(context, ex, logger);
        }
    }

    /// <summary>
    /// Handles DomainException by mapping the error type to an appropriate HTTP status code
    /// and returning a standardized error response.
    /// </summary>
    private static async Task HandleDomainExceptionAsync(HttpContext context, DomainException ex, ILogger logger)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString();

        logger.LogWarning(ex, "Domain exception: {ErrorType} - {Message}. CorrelationId: {CorrelationId}", ex.ErrorType, ex.Message, correlationId);

        var statusCode = MapDomainExceptionToStatusCode(ex.ErrorType);

        var errorResponse = new ErrorResponse
        {
            Type = ex.ErrorType,
            Message = ex.Message,
            Path = context.Request.Path,
            CorrelationId = correlationId,
            Timestamp = DateTime.UtcNow
        };

        await WriteErrorResponseAsync(context, statusCode, errorResponse);
    }

    /// <summary>
    /// Handles ValidationException by returning a 400 Bad Request with field-level error details.
    /// </summary>
    private static async Task HandleValidationExceptionAsync(HttpContext context, ValidationException ex, ILogger logger)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString();

        logger.LogWarning(ex, "Validation exception: {Message}. CorrelationId: {CorrelationId}", ex.Message, correlationId);

        var validationErrors = new List<ValidationErrorDetail>();

        // Extract field-level details from ValidationResult if available
        if (ex.ValidationResult != null)
        {
            foreach (var memberName in ex.ValidationResult.MemberNames)
            {
                validationErrors.Add(new ValidationErrorDetail
                {
                    Field = memberName,
                    Message = ex.ValidationResult.ErrorMessage ?? ex.Message
                });
            }
        }

        // If no specific member names, use a generic validation error
        if (validationErrors.Count == 0)
        {
            validationErrors.Add(new ValidationErrorDetail
            {
                Field = "value",
                Message = ex.Message
            });
        }

        var errorResponse = new ErrorResponse
        {
            Type = "VALIDATION_ERROR",
            Message = "One or more validation errors occurred.",
            Details = validationErrors,
            Path = context.Request.Path,
            CorrelationId = correlationId,
            Timestamp = DateTime.UtcNow
        };

        await WriteErrorResponseAsync(context, StatusCodes.Status400BadRequest, errorResponse);
    }

    /// <summary>
    /// Handles unexpected exceptions by returning a 500 Internal Server Error with INTERNAL_ERROR type.
    /// The actual exception details are logged but not exposed to the client for security.
    /// </summary>
    private static async Task HandleUnexpectedExceptionAsync(HttpContext context, Exception ex, ILogger logger)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString();

        logger.LogError(ex, "Unexpected exception occurred. CorrelationId: {CorrelationId}", correlationId);

        var errorResponse = new ErrorResponse
        {
            Type = "INTERNAL_ERROR",
            Message = "An unexpected error occurred. Please try again later.",
            Path = context.Request.Path,
            CorrelationId = correlationId,
            Timestamp = DateTime.UtcNow
        };

        await WriteErrorResponseAsync(context, StatusCodes.Status500InternalServerError, errorResponse);
    }

    /// <summary>
    /// Maps a domain exception error type to the appropriate HTTP status code.
    /// </summary>
    /// <param name="errorType">The error type from the DomainException.</param>
    /// <returns>The corresponding HTTP status code.</returns>
    private static int MapDomainExceptionToStatusCode(string errorType)
        => errorType switch
        {
            // 400 Bad Request - Client errors
            "INVALID_DOCUMENT" => StatusCodes.Status400BadRequest,
            "DUPLICATE_DOCUMENT" => StatusCodes.Status400BadRequest,
            "INVALID_ACCOUNT" => StatusCodes.Status400BadRequest,
            "INACTIVE_ACCOUNT" => StatusCodes.Status400BadRequest,
            "INVALID_VALUE" => StatusCodes.Status400BadRequest,
            "INVALID_TYPE" => StatusCodes.Status400BadRequest,
            "INSUFFICIENT_FUNDS" => StatusCodes.Status400BadRequest,
            "MISSING_IDEMPOTENCY_KEY" => StatusCodes.Status400BadRequest,
            "DOMAIN_ERROR" => StatusCodes.Status400BadRequest,

            // 401 Unauthorized - Authentication errors
            "USER_UNAUTHORIZED" => StatusCodes.Status401Unauthorized,

            // 403 Forbidden - Authorization errors
            "UNAUTHORIZED" => StatusCodes.Status403Forbidden,

            // 429 Too Many Requests - Rate limiting
            "RATE_LIMIT_EXCEEDED" => StatusCodes.Status429TooManyRequests,

            // Default to 400 for unknown domain errors
            _ => StatusCodes.Status400BadRequest
        };

    /// <summary>
    /// Writes the error response to the HTTP response body as JSON.
    /// </summary>
    private static async Task WriteErrorResponseAsync(HttpContext context, int statusCode, ErrorResponse errorResponse)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, JsonOptions));
    }
}
