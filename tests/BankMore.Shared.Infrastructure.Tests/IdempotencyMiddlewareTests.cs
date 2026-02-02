using BankMore.Shared.Application.Services;
using BankMore.Shared.Infrastructure.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Unit tests for IdempotencyMiddleware.
/// Tests verify idempotency enforcement for write operations.
/// Requirements: 6.1, 6.2, 6.4
/// </summary>
public class IdempotencyMiddlewareTests : IDisposable
{
    private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
    private IHost? _host;
    private HttpClient? _client;

    public IdempotencyMiddlewareTests()
    {
        _idempotencyServiceMock = new Mock<IIdempotencyService>();
    }

    private void SetupHost(RequestDelegate? customEndpoint = null)
    {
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
                            context.Response.StatusCode = 200;
                            context.Response.ContentType = "application/json";
                            await context.Response.WriteAsync("{\"success\":true}");
                        }));
                    });
            })
            .Build();

        _host.Start();
        _client = _host.GetTestClient();
    }

    public void Dispose()
    {
        _client?.Dispose();
        _host?.Dispose();
        GC.SuppressFinalize(this);
    }

    #region Header Constant Tests

    [Fact]
    public void IdempotencyKeyHeader_ShouldBeXIdempotencyKey()
    {
        IdempotencyMiddleware.IdempotencyKeyHeader.Should().Be("X-Idempotency-Key");
    }

    [Fact]
    public void MissingIdempotencyKeyErrorType_ShouldBeMISSING_IDEMPOTENCY_KEY()
    {
        IdempotencyMiddleware.MissingIdempotencyKeyErrorType.Should().Be("MISSING_IDEMPOTENCY_KEY");
    }

    [Fact]
    public void DefaultCacheExpiration_ShouldBe24Hours()
    {
        IdempotencyMiddleware.DefaultCacheExpiration.Should().Be(TimeSpan.FromHours(24));
    }

    #endregion

    #region GET Request Tests (Non-Write Operations)

    [Fact]
    public async Task GetRequest_WithoutIdempotencyKey_ShouldSucceed()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Get, "/");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetRequest_ShouldNotCheckIdempotencyService()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Get, "/");

        // Act
        await _client!.SendAsync(request);

        // Assert
        _idempotencyServiceMock.Verify(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _idempotencyServiceMock.Verify(s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HeadRequest_WithoutIdempotencyKey_ShouldSucceed()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Head, "/");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    [Fact]
    public async Task OptionsRequest_WithoutIdempotencyKey_ShouldSucceed()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Options, "/");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    #endregion

    #region POST Request Tests (Write Operations)

    [Fact]
    public async Task PostRequest_WithoutIdempotencyKey_ShouldReturn400()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostRequest_WithoutIdempotencyKey_ShouldReturnMissingIdempotencyKeyError()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(content);

        // Assert
        errorResponse.GetProperty("type").GetString().Should().Be("MISSING_IDEMPOTENCY_KEY");
        errorResponse.GetProperty("message").GetString().Should().Contain("X-Idempotency-Key");
    }

    [Fact]
    public async Task PostRequest_WithIdempotencyKey_ShouldSucceed()
    {
        // Arrange
        SetupHost();
        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);
        _idempotencyServiceMock.Setup(s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, Guid.NewGuid().ToString());
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    [Fact]
    public async Task PostRequest_WithIdempotencyKey_ShouldCacheSuccessfulResponse()
    {
        // Arrange
        SetupHost();
        var idempotencyKey = Guid.NewGuid().ToString();
        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);
        _idempotencyServiceMock.Setup(s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey);
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        _idempotencyServiceMock.Verify(s => s.SetAsync(
            idempotencyKey,
            It.IsAny<string>(),
            200,
            TimeSpan.FromHours(24),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PostRequest_WithCachedIdempotencyKey_ShouldReturnCachedResponse()
    {
        // Arrange
        SetupHost();
        var idempotencyKey = Guid.NewGuid().ToString();
        var cachedResponse = new IdempotencyResult
        {
            ResponseBody = "{\"cached\":true}",
            StatusCode = 201,
            Timestamp = DateTime.UtcNow
        };
        _idempotencyServiceMock.Setup(s => s.GetAsync(idempotencyKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedResponse);

        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey);
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        content.Should().Be("{\"cached\":true}");
    }

    [Fact]
    public async Task PostRequest_WithCachedIdempotencyKey_ShouldNotExecuteEndpoint()
    {
        // Arrange
        var endpointCalled = false;
        SetupHost(async context =>
        {
            endpointCalled = true;
            context.Response.StatusCode = 200;
            await context.Response.WriteAsync("{\"success\":true}");
        });

        var idempotencyKey = Guid.NewGuid().ToString();
        var cachedResponse = new IdempotencyResult
        {
            ResponseBody = "{\"cached\":true}",
            StatusCode = 200,
            Timestamp = DateTime.UtcNow
        };
        _idempotencyServiceMock.Setup(s => s.GetAsync(idempotencyKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedResponse);

        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, idempotencyKey);
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        endpointCalled.Should().BeFalse();
    }

    #endregion

    #region PUT Request Tests

    [Fact]
    public async Task PutRequest_WithoutIdempotencyKey_ShouldReturn400()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Put, "/");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PutRequest_WithIdempotencyKey_ShouldSucceed()
    {
        // Arrange
        SetupHost();
        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);
        _idempotencyServiceMock.Setup(s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Put, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, Guid.NewGuid().ToString());
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    #endregion

    #region PATCH Request Tests

    [Fact]
    public async Task PatchRequest_WithoutIdempotencyKey_ShouldReturn400()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Patch, "/");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PatchRequest_WithIdempotencyKey_ShouldSucceed()
    {
        // Arrange
        SetupHost();
        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);
        _idempotencyServiceMock.Setup(s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Patch, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, Guid.NewGuid().ToString());
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    #endregion

    #region DELETE Request Tests

    [Fact]
    public async Task DeleteRequest_WithoutIdempotencyKey_ShouldReturn400()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Delete, "/");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task DeleteRequest_WithIdempotencyKey_ShouldSucceed()
    {
        // Arrange
        SetupHost();
        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);
        _idempotencyServiceMock.Setup(s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Delete, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, Guid.NewGuid().ToString());

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    #endregion

    #region Error Response Tests

    [Fact]
    public async Task PostRequest_WithoutIdempotencyKey_ShouldIncludeCorrelationId()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(content);

        // Assert
        errorResponse.TryGetProperty("correlationId", out var correlationId).Should().BeTrue();
        correlationId.GetString().Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task PostRequest_WithoutIdempotencyKey_ShouldIncludePath()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/test");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(content);

        // Assert
        errorResponse.GetProperty("path").GetString().Should().Be("/api/test");
    }

    [Fact]
    public async Task PostRequest_WithoutIdempotencyKey_ShouldIncludeTimestamp()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<JsonElement>(content);

        // Assert
        errorResponse.TryGetProperty("timestamp", out var timestamp).Should().BeTrue();
        DateTime.TryParse(timestamp.GetString(), out var parsedTimestamp).Should().BeTrue();
        // Convert to UTC for comparison since the timestamp is in UTC
        var utcTimestamp = parsedTimestamp.Kind == DateTimeKind.Unspecified 
            ? DateTime.SpecifyKind(parsedTimestamp, DateTimeKind.Utc) 
            : parsedTimestamp.ToUniversalTime();
        utcTimestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    #endregion

    #region Non-Success Status Code Tests

    [Fact]
    public async Task PostRequest_With400Response_ShouldNotCacheResponse()
    {
        // Arrange
        SetupHost(async context =>
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("{\"error\":true}");
        });

        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);

        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, Guid.NewGuid().ToString());
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        _idempotencyServiceMock.Verify(s => s.SetAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<int>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PostRequest_With500Response_ShouldNotCacheResponse()
    {
        // Arrange
        SetupHost(async context =>
        {
            context.Response.StatusCode = 500;
            await context.Response.WriteAsync("{\"error\":true}");
        });

        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);

        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, Guid.NewGuid().ToString());
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        _idempotencyServiceMock.Verify(s => s.SetAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<int>(),
            It.IsAny<TimeSpan>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(202)]
    [InlineData(204)]
    public async Task PostRequest_With2xxResponse_ShouldCacheResponse(int statusCode)
    {
        // Arrange
        SetupHost(async context =>
        {
            context.Response.StatusCode = statusCode;
            if (statusCode != 204)
            {
                await context.Response.WriteAsync("{\"success\":true}");
            }
        });

        _idempotencyServiceMock.Setup(s => s.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IdempotencyResult?)null);
        _idempotencyServiceMock.Setup(s => s.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Add(IdempotencyMiddleware.IdempotencyKeyHeader, Guid.NewGuid().ToString());
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        _idempotencyServiceMock.Verify(s => s.SetAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            statusCode,
            TimeSpan.FromHours(24),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region Empty Idempotency Key Tests

    [Fact]
    public async Task PostRequest_WithEmptyIdempotencyKey_ShouldReturn400()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.TryAddWithoutValidation(IdempotencyMiddleware.IdempotencyKeyHeader, "");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PostRequest_WithWhitespaceIdempotencyKey_ShouldReturn400()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.TryAddWithoutValidation(IdempotencyMiddleware.IdempotencyKeyHeader, "   ");
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    #endregion
}
