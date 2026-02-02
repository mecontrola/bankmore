using Microsoft.AspNetCore.Builder;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Extension methods for registering the <see cref="IdempotencyMiddleware"/> in the application pipeline.
/// </summary>
public static class IdempotencyMiddlewareExtensions
{
    /// <summary>
    /// Adds the idempotency middleware to the application pipeline.
    /// This middleware enforces idempotency for write operations (POST, PUT, PATCH, DELETE)
    /// by requiring an X-Idempotency-Key header and caching successful responses.
    /// </summary>
    /// <remarks>
    /// This middleware should be registered after the correlation ID middleware
    /// so that correlation IDs are available for error responses.
    /// Recommended order:
    /// 1. UseExceptionHandling() - catches all exceptions
    /// 2. UseCorrelationId() - provides correlation ID for error responses
    /// 3. UseIdempotency() - enforces idempotency for write operations
    /// 4. Other middleware...
    /// 
    /// Note: An implementation of <see cref="BankMore.Shared.Application.Services.IIdempotencyService"/>
    /// must be registered in the dependency injection container.
    /// </remarks>
    /// <param name="builder">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseIdempotency(this IApplicationBuilder builder)
        => builder.UseMiddleware<IdempotencyMiddleware>();
}
