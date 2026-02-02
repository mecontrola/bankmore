using Microsoft.AspNetCore.Builder;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Extension methods for registering the <see cref="CorrelationIdMiddleware"/> in the application pipeline.
/// </summary>
public static class CorrelationIdMiddlewareExtensions
{
    /// <summary>
    /// Adds the correlation ID middleware to the application pipeline.
    /// This middleware extracts or generates a correlation ID for each request,
    /// stores it in HttpContext.Items, adds it to response headers, and enriches logs.
    /// </summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder builder)
        => builder.UseMiddleware<CorrelationIdMiddleware>();
}
