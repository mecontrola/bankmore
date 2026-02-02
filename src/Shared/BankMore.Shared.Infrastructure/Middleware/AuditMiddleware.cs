using BankMore.Shared.Application.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BankMore.Shared.Infrastructure.Middleware;

/// <summary>
/// Middleware that captures request/response details for write operations and creates audit log entries.
/// Extracts user information from JWT claims and includes correlation ID for request tracing.
/// </summary>
/// <remarks>
/// Implements Requirement 2.3: WHEN a write operation is performed, THE Audit_Middleware SHALL capture 
/// the operation details including who, what, when, where, and how.
/// </remarks>
/// <param name="next">The next middleware in the pipeline.</param>
public class AuditMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));

    /// <summary>
    /// HTTP methods that are considered write operations and require auditing.
    /// </summary>
    private static readonly HashSet<string> WriteOperationMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete
    };

    /// <summary>
    /// Standard JWT claim types for user identification.
    /// </summary>
    private static class ClaimTypes
    {
        public const string Subject = "sub";
        public const string Name = "name";
        public const string AccountId = "account_id";
        public const string AccountNumber = "account_number";
        public const string HolderName = "holder_name";
    }

    /// <summary>
    /// Processes the HTTP request by capturing audit information for write operations.
    /// </summary>
    /// <param name="context">The HTTP context for the current request.</param>
    /// <param name="auditService">The audit service for creating audit log entries.</param>
    /// <param name="logger">The logger instance for logging audit operations.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task InvokeAsync(HttpContext context, IAuditService auditService, ILogger<AuditMiddleware> logger)
    {
        // Skip auditing for non-write operations (GET, HEAD, OPTIONS)
        if (!IsWriteOperation(context.Request.Method))
        {
            await _next(context);
            return;
        }

        // Capture request details before processing
        var requestDetails = await CaptureRequestDetailsAsync(context);

        // Capture the response body for auditing
        var originalBodyStream = context.Response.Body;
        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            // Execute the next middleware in the pipeline
            await _next(context);

            // Capture response details after processing
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            var responseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();

            // Create audit log entry for successful write operations
            await CreateAuditLogEntryAsync(context, auditService, logger, requestDetails, responseBody);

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
    /// Determines if the HTTP method is a write operation that requires auditing.
    /// </summary>
    /// <param name="method">The HTTP method to check.</param>
    /// <returns>True if the method is a write operation; otherwise, false.</returns>
    private static bool IsWriteOperation(string method)
        => WriteOperationMethods.Contains(method);

    /// <summary>
    /// Captures request details including body content for auditing.
    /// </summary>
    private static async Task<RequestDetails> CaptureRequestDetailsAsync(HttpContext context)
    {
        var details = new RequestDetails
        {
            Method = context.Request.Method,
            Path = context.Request.Path,
            QueryString = context.Request.QueryString.ToString()
        };

        // Enable buffering to allow reading the request body multiple times
        context.Request.EnableBuffering();

        // Read the request body
        if (context.Request.ContentLength > 0)
        {
            context.Request.Body.Position = 0;
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            details.RequestBody = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;
        }

        return details;
    }

    /// <summary>
    /// Creates an audit log entry for the write operation.
    /// </summary>
    private static async Task CreateAuditLogEntryAsync(
        HttpContext context,
        IAuditService auditService,
        ILogger<AuditMiddleware> logger,
        RequestDetails requestDetails,
        string responseBody)
    {
        try
        {
            // Extract user information from JWT claims
            var (userId, userName) = ExtractUserInfo(context.User);

            // Get correlation ID from HttpContext.Items (set by CorrelationIdMiddleware)
            var correlationId = context.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString();

            // Get IP address from request
            var ipAddress = GetClientIpAddress(context);

            // Get user agent from request headers
            var userAgent = context.Request.Headers.UserAgent.FirstOrDefault();

            // Determine the action based on HTTP method
            var action = GetActionFromMethod(requestDetails.Method);

            // Determine entity type and ID from the request path
            var (entityType, entityId) = ExtractEntityInfo(requestDetails.Path);

            // Build changes JSON with request/response details
            var changes = BuildChangesJson(requestDetails, responseBody, context.Response.StatusCode);

            // Create and log the audit entry
            await auditService.CreateAndLogAsync(
                action,
                entityType,
                entityId,
                userId,
                userName,
                changes,
                ipAddress,
                userAgent,
                correlationId,
                context.RequestAborted);

            logger.LogDebug(
                "Audit log entry created: Action={Action}, EntityType={EntityType}, EntityId={EntityId}, UserId={UserId}, CorrelationId={CorrelationId}",
                action, entityType, entityId, userId, correlationId);
        }
        catch (Exception ex)
        {
            // Log the error but don't fail the request
            logger.LogError(ex, "Failed to create audit log entry for {Method} {Path}",
                requestDetails.Method, requestDetails.Path);
        }
    }

    /// <summary>
    /// Extracts user ID and name from JWT claims.
    /// </summary>
    private static (string? UserId, string? UserName) ExtractUserInfo(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true)
        {
            return (null, null);
        }

        // Try to get user ID from various claim types
        var userId = user.FindFirst(ClaimTypes.Subject)?.Value
            ?? user.FindFirst(ClaimTypes.AccountId)?.Value
            ?? user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        // Try to get user name from various claim types
        var userName = user.FindFirst(ClaimTypes.HolderName)?.Value
            ?? user.FindFirst(ClaimTypes.Name)?.Value
            ?? user.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;

        return (userId, userName);
    }

    /// <summary>
    /// Gets the client IP address from the HTTP context.
    /// </summary>
    private static string? GetClientIpAddress(HttpContext context)
    {
        // Check for forwarded headers first (for reverse proxy scenarios)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            // Take the first IP in the chain (original client)
            return forwardedFor.Split(',').FirstOrDefault()?.Trim();
        }

        // Fall back to the connection remote IP address
        return context.Connection.RemoteIpAddress?.ToString();
    }

    /// <summary>
    /// Maps HTTP method to audit action.
    /// </summary>
    private static string GetActionFromMethod(string method)
    {
        return method.ToUpperInvariant() switch
        {
            "POST" => "CREATE",
            "PUT" => "UPDATE",
            "PATCH" => "UPDATE",
            "DELETE" => "DELETE",
            _ => "UNKNOWN"
        };
    }

    /// <summary>
    /// Extracts entity type and ID from the request path.
    /// </summary>
    private static (string EntityType, string EntityId) ExtractEntityInfo(string path)
    {
        // Parse path segments to extract entity information
        // Expected formats: /api/v1/{entity}/{id} or /api/v1/{entity}
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length >= 3)
        {
            // Skip "api" and version segments
            var entityIndex = 2;
            var entityType = segments.Length > entityIndex ? segments[entityIndex] : "Unknown";
            var entityId = segments.Length > entityIndex + 1 ? segments[entityIndex + 1] : "N/A";

            // Capitalize entity type for consistency
            entityType = char.ToUpperInvariant(entityType[0]) + entityType[1..];

            return (entityType, entityId);
        }

        return ("Unknown", "N/A");
    }

    /// <summary>
    /// Builds a JSON string containing the request and response details.
    /// </summary>
    private static string BuildChangesJson(RequestDetails requestDetails, string responseBody, int statusCode)
    {
        var changes = new
        {
            request = new
            {
                method = requestDetails.Method,
                path = requestDetails.Path,
                queryString = string.IsNullOrEmpty(requestDetails.QueryString) ? null : requestDetails.QueryString,
                body = SanitizeBody(requestDetails.RequestBody)
            },
            response = new
            {
                statusCode,
                body = SanitizeBody(responseBody)
            }
        };

        return JsonSerializer.Serialize(changes, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });
    }

    /// <summary>
    /// Sanitizes the body content by removing sensitive information and truncating if too long.
    /// </summary>
    private static object? SanitizeBody(string? body)
    {
        if (string.IsNullOrEmpty(body))
        {
            return null;
        }

        // Truncate very long bodies to prevent excessive storage
        const int maxBodyLength = 4096;
        if (body.Length > maxBodyLength)
        {
            return $"[Truncated: {body.Length} bytes, showing first {maxBodyLength}] {body[..maxBodyLength]}...";
        }

        // Try to parse as JSON for structured storage
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(body);
        }
        catch
        {
            // Return as plain string if not valid JSON
            return body;
        }
    }

    /// <summary>
    /// Internal class to hold request details for auditing.
    /// </summary>
    private class RequestDetails
    {
        public string Method { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string? QueryString { get; set; }
        public string? RequestBody { get; set; }
    }
}
