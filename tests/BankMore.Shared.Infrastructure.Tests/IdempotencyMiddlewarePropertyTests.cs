using BankMore.Shared.Application.Services;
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
using Moq;
using System.Collections.Concurrent;
using System.Text.Json;

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
/// **Validates: Requirements 6.1, 6.2**
/// 
/// Property 17: Idempotency Enforcement
/// *For any* write operation with an X-Idempotency-Key header, if the same key is used for a subsequent 
/// identical request, the response should be identical to the first response without re-executing the operation.
/// </summary>
public class IdempotencyMiddlewarePropertyTests : IDisposable
{
    private IHost? _host;
    private HttpClient? _client;
    private Mock<IIdempotencyService>? _idempotencyServiceMock;
    private readonly ConcurrentDictionary<string, IdempotencyResult> _cache = new();
    private int _endpointExecutionCount;

    public void Dispose()
    {
        _client?.Dispose();
        _host?.Dispose();
        GC.SuppressFinalize(this);
    }

    private void SetupHost(RequestDelegate? customEndpoint = null)
    {
        _idempotencyServiceMock = new Mock<IIdempotencyService>();
        _cache.Clear();
        _endpointExecutionCount = 0;

        // Setup mock to use in-memory cache for realistic behavior
        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) =>
                _cache.TryGetValue(key, out var result) ? result : null);

        _idempotencyServiceMock.Setup(s => s.SetAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<int>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()))
            .Returns((string key, string body, int status, TimeSpan _, CancellationToken __) =>
            {
                _cache[key] = new IdempotencyResult
                {
                    ResponseBody = body,
                    StatusCode = status,
                    Timestamp = DateTime.UtcNow
                };
                return Task.CompletedTask;
            });

        _host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddLogging(builder => builder.AddDebug());
                        services.AddSingleton(_idempotencyServiceMock.Object);
                    })
                    .Configure(app =>
                    {
                        app.UseCorrelationId();
                        app.UseIdempotency();
                        app.Run(customEndpoint ?? (async context =>
                        {
                            Interlocked.Increment(ref _endpointExecutionCount);
                            context.Response.StatusCode = 200;
                            context.Response.ContentType = "application/json";
                            await context.Response.WriteAsync($"{{\"executionCount\":{_endpointExecutionCount},\"timestamp\":\"{DateTime.UtcNow:O}\"}}");
                        }));
                    });
            })
            .Build();

        _host.Start();
        _client = _host.GetTestClient();
    }

    #region Property 17: Idempotency Enforcement - Write Operations Require Header

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.1**
    /// 
    /// For any write operation (POST, PUT, PATCH, DELETE) without an X-Idempotency-Key header,
    /// the middleware should return a 400 Bad Request with MISSING_IDEMPOTENCY_KEY error.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool WriteOperation_WithoutIdempotencyKey_ShouldReturn400(byte methodIndex)
    {
        SetupHost();
        var writeMethods = new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete };
        var method = writeMethods[methodIndex % writeMethods.Length];

        // Arrange
        var request = new HttpRequestMessage(method, "/api/test");
        if (method != HttpMethod.Delete)
        {
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act
        var response = _client!.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        // Assert
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest)
            return false;

        var errorResponse = JsonSerializer.Deserialize<JsonElement>(content);
        return errorResponse.GetProperty("type").GetString() == "MISSING_IDEMPOTENCY_KEY";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.1**
    /// 
    /// For any write operation with a valid X-Idempotency-Key header,
    /// the request should be processed successfully.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool WriteOperation_WithIdempotencyKey_ShouldSucceed(Guid idempotencyKey, byte methodIndex)
    {
        SetupHost();
        var writeMethods = new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete };
        var method = writeMethods[methodIndex % writeMethods.Length];

        // Arrange
        var request = new HttpRequestMessage(method, "/api/test");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
        if (method != HttpMethod.Delete)
        {
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act
        var response = _client!.SendAsync(request).GetAwaiter().GetResult();

        // Assert - Should succeed (2xx status code)
        return (int)response.StatusCode >= 200 && (int)response.StatusCode < 300;
    }

    #endregion

    #region Property 17: Idempotency Enforcement - Cached Response Return

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.2**
    /// 
    /// For any write operation with an X-Idempotency-Key header, if the same key is used
    /// for a subsequent request, the response should be identical to the first response.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool DuplicateRequest_WithSameIdempotencyKey_ShouldReturnIdenticalResponse(Guid idempotencyKey, byte methodIndex)
    {
        SetupHost();
        var writeMethods = new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete };
        var method = writeMethods[methodIndex % writeMethods.Length];

        // Arrange - First request
        var request1 = new HttpRequestMessage(method, "/api/test");
        request1.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
        if (method != HttpMethod.Delete)
        {
            request1.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act - First request
        var response1 = _client!.SendAsync(request1).GetAwaiter().GetResult();
        var content1 = response1.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var statusCode1 = response1.StatusCode;

        // Arrange - Second request with same idempotency key
        var request2 = new HttpRequestMessage(method, "/api/test");
        request2.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
        if (method != HttpMethod.Delete)
        {
            request2.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act - Second request
        var response2 = _client!.SendAsync(request2).GetAwaiter().GetResult();
        var content2 = response2.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        var statusCode2 = response2.StatusCode;

        // Assert - Both responses should be identical
        return statusCode1 == statusCode2 && content1 == content2;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.2**
    /// 
    /// For any write operation with an X-Idempotency-Key header, if the same key is used
    /// for a subsequent request, the operation should NOT be re-executed.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool DuplicateRequest_WithSameIdempotencyKey_ShouldNotReExecuteOperation(Guid idempotencyKey, byte methodIndex)
    {
        SetupHost();
        var writeMethods = new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete };
        var method = writeMethods[methodIndex % writeMethods.Length];

        // Arrange - First request
        var request1 = new HttpRequestMessage(method, "/api/test");
        request1.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
        if (method != HttpMethod.Delete)
        {
            request1.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act - First request
        _client!.SendAsync(request1).GetAwaiter().GetResult();
        var executionCountAfterFirst = _endpointExecutionCount;

        // Arrange - Second request with same idempotency key
        var request2 = new HttpRequestMessage(method, "/api/test");
        request2.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
        if (method != HttpMethod.Delete)
        {
            request2.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act - Second request
        _client!.SendAsync(request2).GetAwaiter().GetResult();
        var executionCountAfterSecond = _endpointExecutionCount;

        // Assert - Endpoint should only be executed once
        return executionCountAfterFirst == 1 && executionCountAfterSecond == 1;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.2**
    /// 
    /// For any write operation, different idempotency keys should result in separate executions.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool DifferentIdempotencyKeys_ShouldExecuteSeparately(Guid key1, Guid key2, byte methodIndex)
    {
        // Skip if keys are the same
        if (key1 == key2) return true;

        SetupHost();
        var writeMethods = new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete };
        var method = writeMethods[methodIndex % writeMethods.Length];

        // Arrange - First request with key1
        var request1 = new HttpRequestMessage(method, "/api/test");
        request1.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, key1.ToString());
        if (method != HttpMethod.Delete)
        {
            request1.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act - First request
        _client!.SendAsync(request1).GetAwaiter().GetResult();
        var executionCountAfterFirst = _endpointExecutionCount;

        // Arrange - Second request with key2
        var request2 = new HttpRequestMessage(method, "/api/test");
        request2.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, key2.ToString());
        if (method != HttpMethod.Delete)
        {
            request2.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act - Second request
        _client!.SendAsync(request2).GetAwaiter().GetResult();
        var executionCountAfterSecond = _endpointExecutionCount;

        // Assert - Both requests should execute (different keys)
        return executionCountAfterFirst == 1 && executionCountAfterSecond == 2;
    }

    #endregion

    #region Property 17: Non-Write Operations Should Not Require Idempotency Key

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.1**
    /// 
    /// For any non-write operation (GET, HEAD, OPTIONS), the middleware should NOT require
    /// an X-Idempotency-Key header.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NonWriteOperation_WithoutIdempotencyKey_ShouldSucceed(byte methodIndex)
    {
        SetupHost();
        var nonWriteMethods = new[] { HttpMethod.Get, HttpMethod.Head, HttpMethod.Options };
        var method = nonWriteMethods[methodIndex % nonWriteMethods.Length];

        // Arrange
        var request = new HttpRequestMessage(method, "/api/test");

        // Act
        var response = _client!.SendAsync(request).GetAwaiter().GetResult();

        // Assert - Should succeed (2xx status code)
        return (int)response.StatusCode >= 200 && (int)response.StatusCode < 300;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.1**
    /// 
    /// For any non-write operation, the idempotency service should NOT be invoked.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NonWriteOperation_ShouldNotInvokeIdempotencyService(byte methodIndex)
    {
        SetupHost();
        var nonWriteMethods = new[] { HttpMethod.Get, HttpMethod.Head, HttpMethod.Options };
        var method = nonWriteMethods[methodIndex % nonWriteMethods.Length];

        // Arrange
        var request = new HttpRequestMessage(method, "/api/test");

        // Act
        _client!.SendAsync(request).GetAwaiter().GetResult();

        // Assert - Idempotency service should not be called
        _idempotencyServiceMock!.Verify(
            s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _idempotencyServiceMock!.Verify(
            s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Never);

        return true;
    }

    #endregion

    #region Property 17: Cached Response Status Code Preservation

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.2**
    /// 
    /// For any successful write operation, the cached response should preserve the original status code.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool CachedResponse_ShouldPreserveStatusCode(Guid idempotencyKey, byte statusCodeIndex)
    {
        var successStatusCodes = new[] { 200, 201, 202, 204 };
        var expectedStatusCode = successStatusCodes[statusCodeIndex % successStatusCodes.Length];

        SetupHost(async context =>
        {
            Interlocked.Increment(ref _endpointExecutionCount);
            context.Response.StatusCode = expectedStatusCode;
            context.Response.ContentType = "application/json";
            if (expectedStatusCode != 204)
            {
                await context.Response.WriteAsync($"{{\"status\":{expectedStatusCode}}}");
            }
        });

        // Arrange - First request
        var request1 = new HttpRequestMessage(HttpMethod.Post, "/api/test");
        request1.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
        request1.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act - First request
        var response1 = _client!.SendAsync(request1).GetAwaiter().GetResult();

        // Arrange - Second request with same idempotency key
        var request2 = new HttpRequestMessage(HttpMethod.Post, "/api/test");
        request2.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
        request2.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act - Second request
        var response2 = _client!.SendAsync(request2).GetAwaiter().GetResult();

        // Assert - Both responses should have the same status code
        return (int)response1.StatusCode == expectedStatusCode &&
               (int)response2.StatusCode == expectedStatusCode;
    }

    #endregion

    #region Property 17: Multiple Duplicate Requests

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.2**
    /// 
    /// For any number of duplicate requests with the same idempotency key,
    /// the operation should only be executed once.
    /// </summary>
    [Property(MaxTest = 30)]
    public bool MultipleDuplicateRequests_ShouldExecuteOnlyOnce(Guid idempotencyKey, byte requestCountByte)
    {
        // Limit request count to 2-5 for reasonable test performance
        var requestCount = Math.Max(2, Math.Min(5, requestCountByte % 4 + 2));

        SetupHost();

        var responses = new List<(System.Net.HttpStatusCode StatusCode, string Content)>();

        for (int i = 0; i < requestCount; i++)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/test");
            request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey.ToString());
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

            var response = _client!.SendAsync(request).GetAwaiter().GetResult();
            var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            responses.Add((response.StatusCode, content));
        }

        // Assert - All responses should be identical
        var firstResponse = responses[0];
        var allResponsesIdentical = responses.All(r =>
            r.StatusCode == firstResponse.StatusCode &&
            r.Content == firstResponse.Content);

        // Assert - Endpoint should only be executed once
        var executedOnce = _endpointExecutionCount == 1;

        return allResponsesIdentical && executedOnce;
    }

    #endregion

    #region Property 17: Idempotency Key Format Variations

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.1, 6.2**
    /// 
    /// For any valid alphanumeric idempotency key, the middleware should accept it
    /// and enforce idempotency correctly.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool AlphanumericIdempotencyKey_ShouldBeAccepted(NonEmptyString nonEmptyString)
    {
        // Filter to alphanumeric characters and common separators
        var idempotencyKey = new string([.. nonEmptyString.Get.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')]);

        // Skip if empty after filtering
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return true;

        SetupHost();

        // Arrange - First request
        var request1 = new HttpRequestMessage(HttpMethod.Post, "/api/test");
        request1.Headers.TryAddWithoutValidation(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey);
        request1.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act - First request
        var response1 = _client!.SendAsync(request1).GetAwaiter().GetResult();
        var content1 = response1.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        // Arrange - Second request with same key
        var request2 = new HttpRequestMessage(HttpMethod.Post, "/api/test");
        request2.Headers.TryAddWithoutValidation(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey);
        request2.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act - Second request
        var response2 = _client!.SendAsync(request2).GetAwaiter().GetResult();
        var content2 = response2.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        // Assert - Both should succeed and return identical responses
        return response1.StatusCode == System.Net.HttpStatusCode.OK &&
               response2.StatusCode == System.Net.HttpStatusCode.OK &&
               content1 == content2 &&
               _endpointExecutionCount == 1;
    }

    #endregion

    #region Property 17: Error Response Format for Missing Key

    /// <summary>
    /// Feature: bankmore-foundation, Property 17: Idempotency Enforcement
    /// **Validates: Requirements 6.1**
    /// 
    /// For any write operation without an idempotency key, the error response should
    /// contain the required fields: type, message, path, correlationId, and timestamp.
    /// </summary>
    [Property(MaxTest = 50)]
    public bool MissingIdempotencyKey_ErrorResponse_ShouldHaveRequiredFields(byte methodIndex, NonEmptyString pathSuffix)
    {
        SetupHost();
        var writeMethods = new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete };
        var method = writeMethods[methodIndex % writeMethods.Length];

        // Generate a valid path
        var cleanPath = new string([.. pathSuffix.Get.Where(c => char.IsLetterOrDigit(c) || c == '/')]);
        var path = string.IsNullOrEmpty(cleanPath) ? "/api/test" : $"/api/{cleanPath}";

        // Arrange
        var request = new HttpRequestMessage(method, path);
        if (method != HttpMethod.Delete)
        {
            request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        }

        // Act
        var response = _client!.SendAsync(request).GetAwaiter().GetResult();
        var content = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        // Assert
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest)
            return false;

        try
        {
            var errorResponse = JsonSerializer.Deserialize<JsonElement>(content);

            var hasType = errorResponse.TryGetProperty("type", out var typeElement) &&
                          typeElement.GetString() == "MISSING_IDEMPOTENCY_KEY";
            var hasMessage = errorResponse.TryGetProperty("message", out var messageElement) &&
                             !string.IsNullOrEmpty(messageElement.GetString());
            var hasPath = errorResponse.TryGetProperty("path", out var pathElement) &&
                          !string.IsNullOrEmpty(pathElement.GetString());
            var hasCorrelationId = errorResponse.TryGetProperty("correlationId", out var correlationIdElement) &&
                                   !string.IsNullOrEmpty(correlationIdElement.GetString());
            var hasTimestamp = errorResponse.TryGetProperty("timestamp", out var timestampElement) &&
                               DateTime.TryParse(timestampElement.GetString(), out _);

            return hasType && hasMessage && hasPath && hasCorrelationId && hasTimestamp;
        }
        catch
        {
            return false;
        }
    }

    #endregion
}
