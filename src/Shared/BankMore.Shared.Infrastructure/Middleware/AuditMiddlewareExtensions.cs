using Microsoft.AspNetCore.Builder;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Extension methods for registering the <see cref="AuditMiddleware"/> in the application pipeline.
/// </summary>
public static class AuditMiddlewareExtensions
{
    /// <summary>
    /// Adds the audit middleware to the application pipeline.
    /// This middleware captures request/response details for write operations (POST, PUT, PATCH, DELETE),
    /// extracts user information from JWT claims, and creates audit log entries with correlation ID.
    /// </summary>
    /// <param name="builder">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    /// <remarks>
    /// This middleware should be registered after the CorrelationIdMiddleware to ensure
    /// the correlation ID is available for audit log entries.
    /// </remarks>
    public static IApplicationBuilder UseAuditLogging(this IApplicationBuilder builder)
        => builder.UseMiddleware<AuditMiddleware>();
}
