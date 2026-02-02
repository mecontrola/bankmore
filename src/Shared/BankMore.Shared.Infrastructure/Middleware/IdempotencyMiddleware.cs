using BankMore.Shared.Application.Responses;
using BankMore.Shared.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Middleware that enforces idempotency for write operations (POST, PUT, PATCH, DELETE).
/// Requires an X-Idempotency-Key header for write operations and caches successful responses
/// to return the same response for duplicate requests.
/// </summary>
/// <remarks>
/// Implements Requirements 6.1, 6.2, 6.4:
/// - WHEN a write operation is received, THE System SHALL require an X-Idempotency-Key header.
/// - IF the idempotency key was previously processed, THEN THE System SHALL return the cached response without re-executing.
/// - IF the X-Idempotency-Key header is missing, THEN THE System SHALL return MISSING_IDEMPOTENCY_KEY error with status 400.
/// </remarks>
/// <param name="next">The next middleware in the pipeline.</param>
public class IdempotencyMiddleware(RequestDelegate next)
{
    /// <summary>
    /// The HTTP header name used for idempotency key.
    /// </summary>
    public const string IdempotencyKeyHeader = "X-Idempotency-Key";

    /// <summary>
    /// The error type returned when the idempotency key header is missing.
    /// </summary>
    public const string MissingIdempotencyKeyErrorType = "MISSING_IDEMPOTENCY_KEY";

    /// <summary>
    /// The default cache expiration time for idempotency records (24 hours).
    /// </summary>
    public static readonly TimeSpan DefaultCacheExpiration = TimeSpan.FromHours(24);

    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// HTTP methods that are considered write operations and require idempotency keys.
    /// </summary>
    private static readonly HashSet<string> WriteOperationMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete
    };

    /// <summary>
    /// Processes the HTTP request by checking for idempotency key on write operations,
    /// returning cached responses for duplicate requests, and caching successful responses.
    /// </summary>
    /// <param name="context">The HTTP context for the current request.</param>
    /// <param name="idempotencyService">The idempotency service for caching responses.</param>
    /// <param name="logger">The logger instance for logging idempotency operations.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context, IIdempotencyService idempotencyService, ILogger<IdempotencyMiddleware> logger)
    {
        // Skip idempotency check for non-write operations (GET, HEAD, OPTIONS)
        if (!IsWriteOperation(context.Request.Method))
        {
            await _next(context);
            return;
        }

        // Extract idempotency key from request headers
        var idempotencyKey = context.Request.Headers[IdempotencyKeyHeader].FirstOrDefault();

        // Return error if idempotency key is missing or whitespace for write operations
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            logger.LogWarning("Missing idempotency key for write operation {Method} {Path}",
                context.Request.Method, context.Request.Path);

            await WriteMissingIdempotencyKeyErrorAsync(context);
            return;
        }

        // Check if we have a cached response for this idempotency key
        var cachedResult = await idempotencyService.GetAsync(idempotencyKey, context.RequestAborted);
        if (cachedResult != null)
        {
            logger.LogInformation("Returning cached response for idempotency key {Key}", idempotencyKey);
            await WriteCachedResponseAsync(context, cachedResult);
            return;
        }

        // Capture the response body for caching
        var originalBodyStream = context.Response.Body;
        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            // Execute the next middleware in the pipeline
            await _next(context);

            // Cache successful responses (2xx status codes)
            if (IsSuccessStatusCode(context.Response.StatusCode))
            {
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                var responseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();

                await idempotencyService.SetAsync(
                    idempotencyKey,
                    responseBody,
                    context.Response.StatusCode,
                    DefaultCacheExpiration,
                    context.RequestAborted);

                logger.LogDebug("Cached response for idempotency key {Key} with status {StatusCode}",
                    idempotencyKey, context.Response.StatusCode);
            }

            // Copy the response body to the original stream
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalBodyStream);
        }
        finally
        {
            // Restore the original response body stream
            context.Response.Body = originalBodyStream;
        }
    }

    /// <summary>
    /// Determines if the HTTP method is a write operation that requires idempotency.
    /// </summary>
    /// <param name="method">The HTTP method to check.</param>
    /// <returns>True if the method is a write operation; otherwise, false.</returns>
    private static bool IsWriteOperation(string method)
        => WriteOperationMethods.Contains(method);

    /// <summary>
    /// Determines if the HTTP status code indicates a successful response (2xx).
    /// </summary>
    /// <param name="statusCode">The HTTP status code to check.</param>
    /// <returns>True if the status code is in the 2xx range; otherwise, false.</returns>
    private static bool IsSuccessStatusCode(int statusCode)
        => statusCode >= 200 && statusCode < 300;

    /// <summary>
    /// Writes the MISSING_IDEMPOTENCY_KEY error response to the HTTP context.
    /// </summary>
    private static async Task WriteMissingIdempotencyKeyErrorAsync(HttpContext context)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString();

        var errorResponse = new ErrorResponse
        {
            Type = MissingIdempotencyKeyErrorType,
            Message = "X-Idempotency-Key header is required for write operations",
            Path = context.Request.Path,
            CorrelationId = correlationId,
            Timestamp = DateTime.UtcNow
        };

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, JsonOptions));
    }

    /// <summary>
    /// Writes the cached response to the HTTP context.
    /// </summary>
    private static async Task WriteCachedResponseAsync(HttpContext context, IdempotencyResult cachedResult)
    {
        context.Response.StatusCode = cachedResult.StatusCode;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsync(cachedResult.ResponseBody);
    }
}
