using BankMore.Shared.Domain.Exceptions;
using BankMore.Shared.Infrastructure.Middleware;
using FluentAssertions;
using FsCheck;
using FsCheck.Xunit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
/// Feature: bankmore-foundation, Property 26: Validation Error Response Format
/// **Validates: Requirements 2.2, 14.1, 14.3**
/// 
/// Property 5: Exception Handling Standardization
/// *For any* unhandled exception thrown during request processing, the response should be a JSON object 
/// containing `type`, `message`, `timestamp`, `path`, and `correlationId` fields with appropriate HTTP status code.
/// 
/// Property 26: Validation Error Response Format
/// *For any* request that fails validation, the response should have HTTP status 400 and contain a JSON body 
/// with `type`, `message`, and `details` fields where details includes field-level error information.
/// </summary>
public class ExceptionHandlingMiddlewarePropertyTests : IDisposable
{
    private readonly IHost _host;
    private readonly HttpClient _client;
    private static DomainException? _domainExceptionToThrow;
    private static ValidationException? _validationExceptionToThrow;
    private static Exception? _unexpectedExceptionToThrow;
    private static bool _throwDomainException;
    private static bool _throwValidationException;
    private static bool _throwUnexpectedException;

    public ExceptionHandlingMiddlewarePropertyTests()
    {
        _host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddLogging(builder => builder.AddDebug());
                    })
                    .Configure(app =>
                    {
                        // First add correlation ID middleware to ensure correlationId is available
                        app.UseCorrelationId();
                        // Then add exception handling middleware
                        app.UseExceptionHandling();
                        app.Run(async context =>
                        {
                            // Throw configured exception based on test setup
                            if (_throwDomainException && _domainExceptionToThrow != null)
                            {
                                throw _domainExceptionToThrow;
                            }
                            if (_throwValidationException && _validationExceptionToThrow != null)
                            {
                                throw _validationExceptionToThrow;
                            }
                            if (_throwUnexpectedException && _unexpectedExceptionToThrow != null)
                            {
                                throw _unexpectedExceptionToThrow;
                            }

                            // Normal response if no exception configured
                            context.Response.StatusCode = 200;
                            await context.Response.WriteAsync("OK");
                        });
                    });
            })
            .Build();

        _host.Start();
        _client = _host.GetTestClient();
        ResetExceptionState();
    }

    private static void ResetExceptionState()
    {
        _domainExceptionToThrow = null;
        _validationExceptionToThrow = null;
        _unexpectedExceptionToThrow = null;
        _throwDomainException = false;
        _throwValidationException = false;
        _throwUnexpectedException = false;
    }

    public void Dispose()
    {
        ResetExceptionState();
        _client.Dispose();
        _host.Dispose();

        GC.SuppressFinalize(this);
    }

    #region Property 5: Exception Handling Standardization - DomainException Tests

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any DomainException with a custom error type and message, the response should contain
    /// the error type, message, timestamp, path, and correlationId fields.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool DomainException_ShouldReturnStandardizedErrorResponse(
        NonEmptyString errorType,
        NonEmptyString message)
    {
        ResetExceptionState();

        // Filter to alphanumeric characters for valid error types
        var cleanErrorType = new string([.. errorType.Get.Where(c => char.IsLetterOrDigit(c) || c == '_')]);
        if (string.IsNullOrEmpty(cleanErrorType))
            cleanErrorType = "DOMAIN_ERROR";

        _domainExceptionToThrow = new DomainException(message.Get, cleanErrorType);
        _throwDomainException = true;

        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/test/path");

        // Act
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        // Assert - All required fields should be present
        var hasType = root.TryGetProperty("type", out var typeElement) && typeElement.GetString() == cleanErrorType;
        var hasMessage = root.TryGetProperty("message", out var messageElement) && messageElement.GetString() == message.Get;
        var hasTimestamp = root.TryGetProperty("timestamp", out var timestampElement) &&
                          DateTime.TryParse(timestampElement.GetString(), out _);
        var hasPath = root.TryGetProperty("path", out var pathElement) && pathElement.GetString() == "/test/path";
        var hasCorrelationId = root.TryGetProperty("correlationId", out var correlationIdElement) &&
                              !string.IsNullOrEmpty(correlationIdElement.GetString());

        return hasType && hasMessage && hasTimestamp && hasPath && hasCorrelationId;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any DomainException with error type INSUFFICIENT_FUNDS, the response should have HTTP status 400.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool DomainException_InsufficientFunds_ShouldReturn400(NonEmptyString message)
    {
        ResetExceptionState();
        _domainExceptionToThrow = new DomainException(message.Get, "INSUFFICIENT_FUNDS");
        _throwDomainException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        return response.StatusCode == HttpStatusCode.BadRequest;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any DomainException with error type USER_UNAUTHORIZED, the response should have HTTP status 401.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool DomainException_UserUnauthorized_ShouldReturn401(NonEmptyString message)
    {
        ResetExceptionState();
        _domainExceptionToThrow = new DomainException(message.Get, "USER_UNAUTHORIZED");
        _throwDomainException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        return response.StatusCode == HttpStatusCode.Unauthorized;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any DomainException with error type UNAUTHORIZED, the response should have HTTP status 403.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool DomainException_Unauthorized_ShouldReturn403(NonEmptyString message)
    {
        ResetExceptionState();
        _domainExceptionToThrow = new DomainException(message.Get, "UNAUTHORIZED");
        _throwDomainException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        return response.StatusCode == HttpStatusCode.Forbidden;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any DomainException with error type RATE_LIMIT_EXCEEDED, the response should have HTTP status 429.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool DomainException_RateLimitExceeded_ShouldReturn429(NonEmptyString message)
    {
        ResetExceptionState();
        _domainExceptionToThrow = new DomainException(message.Get, "RATE_LIMIT_EXCEEDED");
        _throwDomainException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        return response.StatusCode == HttpStatusCode.TooManyRequests;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any DomainException with various 400-level error types, the response should have HTTP status 400.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool DomainException_400ErrorTypes_ShouldReturn400(byte errorTypeIndex, NonEmptyString message)
    {
        ResetExceptionState();
        var errorTypes = new[]
        {
            "INVALID_DOCUMENT",
            "DUPLICATE_DOCUMENT",
            "INVALID_ACCOUNT",
            "INACTIVE_ACCOUNT",
            "INVALID_VALUE",
            "INVALID_TYPE",
            "MISSING_IDEMPOTENCY_KEY",
            "DOMAIN_ERROR"
        };
        var errorType = errorTypes[errorTypeIndex % errorTypes.Length];

        _domainExceptionToThrow = new DomainException(message.Get, errorType);
        _throwDomainException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        return response.StatusCode == HttpStatusCode.BadRequest;
    }

    #endregion

    #region Property 5: Exception Handling Standardization - Unexpected Exception Tests

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any unexpected exception, the response should have HTTP status 500 and type INTERNAL_ERROR.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool UnexpectedException_ShouldReturn500WithInternalError(NonEmptyString message)
    {
        ResetExceptionState();
        _unexpectedExceptionToThrow = new Exception(message.Get);
        _throwUnexpectedException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        var is500 = response.StatusCode == HttpStatusCode.InternalServerError;
        var hasInternalErrorType = root.TryGetProperty("type", out var typeElement) &&
                                   typeElement.GetString() == "INTERNAL_ERROR";

        return is500 && hasInternalErrorType;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any unexpected exception, the response should contain all required fields
    /// (type, message, timestamp, path, correlationId) but NOT expose the actual exception message.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool UnexpectedException_ShouldNotExposeActualExceptionMessage(NonEmptyString sensitiveMessage)
    {
        ResetExceptionState();
        _unexpectedExceptionToThrow = new Exception(sensitiveMessage.Get);
        _throwUnexpectedException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/test/secure");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        // The actual exception message should NOT be in the response
        var messageElement = root.GetProperty("message").GetString();
        var doesNotContainSensitiveMessage = messageElement != sensitiveMessage.Get;

        // All required fields should still be present
        var hasType = root.TryGetProperty("type", out _);
        var hasMessage = root.TryGetProperty("message", out _);
        var hasTimestamp = root.TryGetProperty("timestamp", out _);
        var hasPath = root.TryGetProperty("path", out _);
        var hasCorrelationId = root.TryGetProperty("correlationId", out _);

        return doesNotContainSensitiveMessage && hasType && hasMessage && hasTimestamp && hasPath && hasCorrelationId;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any unexpected exception, the response should contain the correct request path.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool UnexpectedException_ShouldContainCorrectPath(PositiveInt pathSuffix)
    {
        ResetExceptionState();
        var path = $"/api/v1/resource/{pathSuffix.Get}";
        _unexpectedExceptionToThrow = new Exception("Test error");
        _throwUnexpectedException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, path);
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        return root.TryGetProperty("path", out var pathElement) && pathElement.GetString() == path;
    }

    #endregion

    #region Property 26: Validation Error Response Format

    /// <summary>
    /// Feature: bankmore-foundation, Property 26: Validation Error Response Format
    /// **Validates: Requirements 14.3**
    /// 
    /// For any request that fails validation, the response should have HTTP status 400.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidationException_ShouldReturn400(NonEmptyString message)
    {
        ResetExceptionState();
        _validationExceptionToThrow = new ValidationException(message.Get);
        _throwValidationException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        return response.StatusCode == HttpStatusCode.BadRequest;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 26: Validation Error Response Format
    /// **Validates: Requirements 14.3**
    /// 
    /// For any validation exception, the response should contain type, message, and details fields.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidationException_ShouldContainRequiredFields(NonEmptyString message)
    {
        ResetExceptionState();
        _validationExceptionToThrow = new ValidationException(message.Get);
        _throwValidationException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        var hasType = root.TryGetProperty("type", out var typeElement) &&
                     typeElement.GetString() == "VALIDATION_ERROR";
        var hasMessage = root.TryGetProperty("message", out _);
        var hasDetails = root.TryGetProperty("details", out _);

        return hasType && hasMessage && hasDetails;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 26: Validation Error Response Format
    /// **Validates: Requirements 14.3**
    /// 
    /// For any validation exception with a ValidationResult containing member names,
    /// the details should include field-level error information.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidationException_WithMemberNames_ShouldIncludeFieldLevelDetails(
        NonEmptyString fieldName,
        NonEmptyString errorMessage)
    {
        ResetExceptionState();

        // Filter to valid field names (alphanumeric)
        var cleanFieldName = new string([.. fieldName.Get.Where(char.IsLetterOrDigit)]);
        if (string.IsNullOrEmpty(cleanFieldName))
            cleanFieldName = "field";

        var validationResult = new ValidationResult(errorMessage.Get, [cleanFieldName]);
        _validationExceptionToThrow = new ValidationException(validationResult, null, null);
        _throwValidationException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        // Details should be an array with field-level errors
        if (!root.TryGetProperty("details", out var detailsElement))
            return false;

        if (detailsElement.ValueKind != JsonValueKind.Array)
            return false;

        // Should have at least one error detail
        if (detailsElement.GetArrayLength() == 0)
            return false;

        // First error should have field and message
        var firstError = detailsElement[0];
        var hasField = firstError.TryGetProperty("field", out var fieldElement) &&
                      fieldElement.GetString() == cleanFieldName;
        var hasErrorMessage = firstError.TryGetProperty("message", out var msgElement) &&
                             msgElement.GetString() == errorMessage.Get;

        return hasField && hasErrorMessage;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 26: Validation Error Response Format
    /// **Validates: Requirements 14.3**
    /// 
    /// For any validation exception with multiple member names, all fields should be included in details.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool ValidationException_WithMultipleMemberNames_ShouldIncludeAllFields(byte fieldCountByte)
    {
        ResetExceptionState();

        // Limit field count to 2-5 for reasonable test performance
        var fieldCount = Math.Max(2, Math.Min(5, fieldCountByte % 4 + 2));
        var fieldNames = Enumerable.Range(1, fieldCount).Select(i => $"field{i}").ToArray();

        var validationResult = new ValidationResult("Multiple validation errors", fieldNames);
        _validationExceptionToThrow = new ValidationException(validationResult, null, null);
        _throwValidationException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        if (!root.TryGetProperty("details", out var detailsElement))
            return false;

        if (detailsElement.ValueKind != JsonValueKind.Array)
            return false;

        // Should have one error detail per field
        if (detailsElement.GetArrayLength() != fieldCount)
            return false;

        // All field names should be present
        var detailFields = new HashSet<string>();
        foreach (var detail in detailsElement.EnumerateArray())
        {
            if (detail.TryGetProperty("field", out var fieldElement))
            {
                detailFields.Add(fieldElement.GetString() ?? "");
            }
        }

        return fieldNames.All(f => detailFields.Contains(f));
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 26: Validation Error Response Format
    /// **Validates: Requirements 14.3**
    /// 
    /// For any validation exception without specific member names, a default field should be used.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ValidationException_WithoutMemberNames_ShouldUseDefaultField(NonEmptyString message)
    {
        ResetExceptionState();
        _validationExceptionToThrow = new ValidationException(message.Get);
        _throwValidationException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        if (!root.TryGetProperty("details", out var detailsElement))
            return false;

        if (detailsElement.ValueKind != JsonValueKind.Array || detailsElement.GetArrayLength() == 0)
            return false;

        // Should have a default field name
        var firstError = detailsElement[0];
        return firstError.TryGetProperty("field", out var fieldElement) &&
               !string.IsNullOrEmpty(fieldElement.GetString());
    }

    #endregion

    #region Common Error Response Structure Tests

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any exception type, the response should be valid JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AnyException_ShouldReturnValidJson(byte exceptionTypeIndex, NonEmptyString message)
    {
        ResetExceptionState();

        switch (exceptionTypeIndex % 3)
        {
            case 0:
                _domainExceptionToThrow = new DomainException(message.Get);
                _throwDomainException = true;
                break;
            case 1:
                _validationExceptionToThrow = new ValidationException(message.Get);
                _throwValidationException = true;
                break;
            case 2:
                _unexpectedExceptionToThrow = new Exception(message.Get);
                _throwUnexpectedException = true;
                break;
        }

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        try
        {
            JsonDocument.Parse(content);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any exception type, the response Content-Type should be application/json.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AnyException_ShouldReturnJsonContentType(byte exceptionTypeIndex, NonEmptyString message)
    {
        ResetExceptionState();

        switch (exceptionTypeIndex % 3)
        {
            case 0:
                _domainExceptionToThrow = new DomainException(message.Get);
                _throwDomainException = true;
                break;
            case 1:
                _validationExceptionToThrow = new ValidationException(message.Get);
                _throwValidationException = true;
                break;
            case 2:
                _unexpectedExceptionToThrow = new Exception(message.Get);
                _throwUnexpectedException = true;
                break;
        }

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        return response.Content.Headers.ContentType?.MediaType == "application/json";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any exception, the timestamp should be a valid ISO 8601 date close to current time.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AnyException_TimestampShouldBeValidAndRecent(byte exceptionTypeIndex)
    {
        ResetExceptionState();

        switch (exceptionTypeIndex % 3)
        {
            case 0:
                _domainExceptionToThrow = new DomainException("Test error");
                _throwDomainException = true;
                break;
            case 1:
                _validationExceptionToThrow = new ValidationException("Test error");
                _throwValidationException = true;
                break;
            case 2:
                _unexpectedExceptionToThrow = new Exception("Test error");
                _throwUnexpectedException = true;
                break;
        }

        var beforeRequest = DateTime.UtcNow.AddSeconds(-5);
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var afterRequest = DateTime.UtcNow.AddSeconds(5);

        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        if (!root.TryGetProperty("timestamp", out var timestampElement))
            return false;

        // Parse as DateTimeOffset to handle timezone correctly, then convert to UTC
        if (!DateTimeOffset.TryParse(timestampElement.GetString(), out var timestampOffset))
            return false;

        var timestamp = timestampOffset.UtcDateTime;

        // Timestamp should be between before and after request times (with some tolerance)
        return timestamp >= beforeRequest && timestamp <= afterRequest;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 5: Exception Handling Standardization
    /// **Validates: Requirements 2.2, 14.1**
    /// 
    /// For any exception, the correlationId should match the X-Correlation-Id header if provided.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AnyException_CorrelationIdShouldMatchRequestHeader(Guid correlationId)
    {
        ResetExceptionState();
        _domainExceptionToThrow = new DomainException("Test error");
        _throwDomainException = true;

        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add(CorrelationIdMiddleware.CorrelationIdHeader, correlationId.ToString());

        var response = _client.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var document = JsonDocument.Parse(content);
        var root = document.RootElement;

        return root.TryGetProperty("correlationId", out var correlationIdElement) &&
               correlationIdElement.GetString() == correlationId.ToString();
    }

    #endregion
}
