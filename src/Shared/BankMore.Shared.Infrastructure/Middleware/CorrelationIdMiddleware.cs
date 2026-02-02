using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog.Context;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Middleware that extracts or generates a correlation ID for request tracking across services.
/// The correlation ID is stored in HttpContext.Items, added to response headers, and pushed to Serilog LogContext.
/// </summary>
/// <remarks>
/// Implements Requirement 2.1: WHEN a request is received, THE CorrelationId_Middleware SHALL extract 
/// or generate a correlation ID and include it in all logs and responses.
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="CorrelationIdMiddleware"/> class.
/// </remarks>
/// <param name="next">The next middleware in the pipeline.</param>
public class CorrelationIdMiddleware(RequestDelegate next)
{
    /// <summary>
    /// The HTTP header name used for correlation ID propagation.
    /// </summary>
    public const string CorrelationIdHeader = "X-Correlation-Id";

    /// <summary>
    /// The key used to store the correlation ID in HttpContext.Items.
    /// </summary>
    public const string CorrelationIdItemKey = "CorrelationId";

    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));

    /// <summary>
    /// Processes the HTTP request by extracting or generating a correlation ID,
    /// storing it in the context, adding it to response headers, and enriching logs.
    /// </summary>
    /// <param name="context">The HTTP context for the current request.</param>
    /// <param name="logger">The logger instance for logging correlation ID operations.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context, ILogger<CorrelationIdMiddleware> logger)
    {
        // Extract correlation ID from request headers or generate a new one
        var correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        // Store correlation ID in HttpContext.Items for access by other components
        context.Items[CorrelationIdItemKey] = correlationId;

        // Add correlation ID to response headers when the response starts
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdHeader] = correlationId;
            return Task.CompletedTask;
        });

        // Push correlation ID to Serilog LogContext for structured logging enrichment
        // and use ILogger.BeginScope for Microsoft.Extensions.Logging integration
        using (LogContext.PushProperty(CorrelationIdItemKey, correlationId))
        using (logger.BeginScope(new Dictionary<string, object> { [CorrelationIdItemKey] = correlationId }))
        {
            logger.LogDebug("Processing request with correlation ID: {CorrelationId}", correlationId);
            await _next(context);
        }
    }
}
