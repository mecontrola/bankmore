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

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
/// **Validates: Requirements 2.1**
/// 
/// Property 4: Correlation ID Propagation
/// *For any* HTTP request processed by the system, the response should contain an `X-Correlation-Id` header.
/// If the request included this header, the response should echo the same value; otherwise, a new UUID should be generated.
/// </summary>
public class CorrelationIdMiddlewarePropertyTests : IDisposable
{
    private readonly IHost _host;
    private readonly HttpClient _client;

    public CorrelationIdMiddlewarePropertyTests()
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
                        app.UseCorrelationId();
                        app.Run(async context =>
                        {
                            // Simple endpoint that returns 200 OK
                            context.Response.StatusCode = 200;
                            await context.Response.WriteAsync("OK");
                        });
                    });
            })
            .Build();

        _host.Start();
        _client = _host.GetTestClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _host.Dispose();

        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any HTTP request without a correlation ID header, the response should contain
    /// an X-Correlation-Id header with a valid UUID value.
    /// </summary>
    [Property(MaxTest = 25)]
    public async Task<bool> Request_WithoutCorrelationId_ShouldGenerateNewUuid()
    {
        // Arrange - iteration parameter ensures property runs multiple times with different seeds
        var request = new HttpRequestMessage(HttpMethod.Get, "/");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
        if (!hasHeader) return false;

        var correlationId = values!.First();

        // Should be a valid GUID
        return Guid.TryParse(correlationId, out var parsedGuid) && parsedGuid != Guid.Empty;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any HTTP request with a GUID correlation ID, the response should echo
    /// the exact same GUID value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Request_WithGuidCorrelationId_ShouldEchoExactGuid(Guid guid)
    {
        var correlationId = guid.ToString();

        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add(CorrelationIdMiddleware.CorrelationIdHeader, correlationId);

        // Act
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        // Assert
        var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
        if (!hasHeader) return false;

        var responseCorrelationId = values!.First();

        return responseCorrelationId == correlationId;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any HTTP request without a correlation ID, each request should generate
    /// a unique correlation ID (no duplicates across multiple requests).
    /// </summary>
    [Property(MaxTest = 50)]
    public bool MultipleRequests_WithoutCorrelationId_ShouldGenerateUniqueIds(byte countByte)
    {
        // Limit count to 2-10 for reasonable test performance
        var count = Math.Max(2, Math.Min(10, countByte % 9 + 2));
        var correlationIds = new HashSet<string>();

        for (int i = 0; i < count; i++)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/");
            var response = _client.SendAsync(request).GetAwaiter().GetResult();

            var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
            if (!hasHeader) return false;

            correlationIds.Add(values!.First());
        }

        // All correlation IDs should be unique
        return correlationIds.Count == count;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any HTTP method (GET, POST, PUT, DELETE, PATCH), the correlation ID
    /// should be present in the response.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool AnyHttpMethod_ShouldHaveCorrelationIdInResponse(byte methodIndex)
    {
        var methods = new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete, HttpMethod.Patch, HttpMethod.Head, HttpMethod.Options };
        var method = methods[methodIndex % methods.Length];

        // Arrange
        var request = new HttpRequestMessage(method, "/");

        // Act
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        // Assert
        var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
        if (!hasHeader) return false;

        var correlationId = values!.First();
        return !string.IsNullOrEmpty(correlationId);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any alphanumeric correlation ID provided in the request,
    /// the response should echo the same value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Request_WithAlphanumericCorrelationId_ShouldEchoValue(NonEmptyString nonEmptyString)
    {
        // Filter to alphanumeric characters only to avoid header validation issues
        var correlationId = new string([.. nonEmptyString.Get.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')]);

        // Skip if empty after filtering
        if (string.IsNullOrEmpty(correlationId))
            return true;

        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.CorrelationIdHeader, correlationId);

        // Act
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        // Assert
        var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
        if (!hasHeader) return false;

        var responseCorrelationId = values!.First();

        return responseCorrelationId == correlationId;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// The correlation ID header name should be exactly "X-Correlation-Id".
    /// </summary>
    [Fact]
    public void CorrelationIdHeader_ShouldBeXCorrelationId()
    {
        CorrelationIdMiddleware.CorrelationIdHeader.Should().Be("X-Correlation-Id");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any request, the response should always have exactly one correlation ID header value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Response_ShouldHaveExactlyOneCorrelationIdValue(bool includeHeader)
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        if (includeHeader)
        {
            request.Headers.Add(CorrelationIdMiddleware.CorrelationIdHeader, Guid.NewGuid().ToString());
        }

        // Act
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        // Assert
        var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
        if (!hasHeader) return false;

        return values!.Count() == 1;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any request with a custom string correlation ID (not a GUID),
    /// the response should echo the same value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Request_WithCustomCorrelationId_ShouldEchoValue(PositiveInt seed)
    {
        // Generate various custom correlation ID formats
        var customIds = new[]
        {
            $"request-{seed.Get}",
            $"trace-{seed.Get:X8}",
            $"correlation_{seed.Get}",
            $"req{seed.Get}abc",
            $"test-{seed.Get}-id"
        };
        var correlationId = customIds[seed.Get % customIds.Length];

        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add(CorrelationIdMiddleware.CorrelationIdHeader, correlationId);

        // Act
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        // Assert
        var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
        if (!hasHeader) return false;

        var responseCorrelationId = values!.First();

        return responseCorrelationId == correlationId;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 4: Correlation ID Propagation
    /// **Validates: Requirements 2.1**
    /// 
    /// For any generated correlation ID (when not provided), it should be a valid GUID format.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool GeneratedCorrelationId_ShouldBeValidGuidFormat(byte _)
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/");

        // Act
        var response = _client.SendAsync(request).GetAwaiter().GetResult();

        // Assert
        var hasHeader = response.Headers.TryGetValues(CorrelationIdMiddleware.CorrelationIdHeader, out var values);
        if (!hasHeader) return false;

        var correlationId = values!.First();

        // Should be a valid GUID
        var isValidGuid = Guid.TryParse(correlationId, out var parsedGuid);

        // Should not be empty GUID
        var isNotEmpty = parsedGuid != Guid.Empty;

        return isValidGuid && isNotEmpty;
    }
}
