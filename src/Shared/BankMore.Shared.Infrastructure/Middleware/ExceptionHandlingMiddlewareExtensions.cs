using Microsoft.AspNetCore.Builder;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Extension methods for registering the <see cref="ExceptionHandlingMiddleware"/> in the application pipeline.
/// </summary>
public static class ExceptionHandlingMiddlewareExtensions
{
    /// <summary>
    /// Adds the exception handling middleware to the application pipeline.
    /// This middleware catches DomainException, ValidationException, and unexpected exceptions,
    /// returning standardized error responses with appropriate HTTP status codes.
    /// </summary>
    /// <remarks>
    /// This middleware should be registered early in the pipeline to catch exceptions from all subsequent middleware.
    /// Recommended order:
    /// 1. UseExceptionHandling() - catches all exceptions
    /// 2. UseCorrelationId() - provides correlation ID for error responses
    /// 3. Other middleware...
    /// </remarks>
    /// <param name="builder">The application builder.</param>
    /// <returns>The application builder for chaining.</returns>
    public static IApplicationBuilder UseExceptionHandling(this IApplicationBuilder builder)
        => builder.UseMiddleware<ExceptionHandlingMiddleware>();
}
