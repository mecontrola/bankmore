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
using System.Security.Claims;
using System.Text;

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Unit tests for AuditMiddleware.
/// Tests verify audit logging for write operations.
/// Requirements: 2.3, 11.1, 11.2
/// </summary>
public class AuditMiddlewareTests : IDisposable
{
    private readonly Mock<IAuditService> _auditServiceMock;
    private IHost? _host;
    private HttpClient? _client;

    public AuditMiddlewareTests()
    {
        _auditServiceMock = new Mock<IAuditService>();
    }

    private void SetupHost(RequestDelegate? customEndpoint = null, bool useAuthentication = false)
    {
        _host = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddLogging(builder => builder.AddDebug());
                        services.AddSingleton(_auditServiceMock.Object);
                        if (useAuthentication)
                        {
                            services.AddAuthentication("Test")
                                .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthHandler>("Test", null);
                        }
                    })
                    .Configure(app =>
                    {
                        app.UseCorrelationId();
                        if (useAuthentication)
                        {
                            app.UseAuthentication();
                        }
                        app.UseAuditLogging();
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

    #region GET Request Tests (Non-Write Operations)

    [Fact]
    public async Task GetRequest_ShouldNotCreateAuditLog()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/accounts/123");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        _auditServiceMock.Verify(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HeadRequest_ShouldNotCreateAuditLog()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Head, "/api/v1/accounts/123");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        _auditServiceMock.Verify(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task OptionsRequest_ShouldNotCreateAuditLog()
    {
        // Arrange
        SetupHost();
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/accounts/123");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        _auditServiceMock.Verify(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion

    #region POST Request Tests (Write Operations)

    [Fact]
    public async Task PostRequest_ShouldCreateAuditLog()
    {
        // Arrange
        SetupHost();
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Content = new StringContent("{\"name\":\"John\"}", Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        _auditServiceMock.Verify(s => s.CreateAndLogAsync(
            "CREATE",
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PostRequest_ShouldCaptureCorrelationId()
    {
        // Arrange
        SetupHost();
        string? capturedCorrelationId = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedCorrelationId = correlationId;
                })
            .Returns(Task.CompletedTask);

        var correlationId = Guid.NewGuid().ToString();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Headers.Add("X-Correlation-Id", correlationId);
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedCorrelationId.Should().Be(correlationId);
    }

    [Fact]
    public async Task PostRequest_ShouldCaptureUserAgent()
    {
        // Arrange
        SetupHost();
        string? capturedUserAgent = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedUserAgent = userAgent;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Headers.UserAgent.ParseAdd("TestClient/1.0");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedUserAgent.Should().Contain("TestClient/1.0");
    }

    [Fact]
    public async Task PostRequest_ShouldCaptureRequestBody()
    {
        // Arrange
        SetupHost();
        string? capturedChanges = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedChanges = changes;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Content = new StringContent("{\"name\":\"John Doe\"}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedChanges.Should().NotBeNull();
        capturedChanges.Should().Contain("John Doe");
    }

    #endregion

    #region PUT Request Tests

    [Fact]
    public async Task PutRequest_ShouldCreateAuditLogWithUpdateAction()
    {
        // Arrange
        SetupHost();
        string? capturedAction = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedAction = action;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/accounts/123");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedAction.Should().Be("UPDATE");
    }

    #endregion

    #region PATCH Request Tests

    [Fact]
    public async Task PatchRequest_ShouldCreateAuditLogWithUpdateAction()
    {
        // Arrange
        SetupHost();
        string? capturedAction = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedAction = action;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Patch, "/api/v1/accounts/123");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedAction.Should().Be("UPDATE");
    }

    #endregion

    #region DELETE Request Tests

    [Fact]
    public async Task DeleteRequest_ShouldCreateAuditLogWithDeleteAction()
    {
        // Arrange
        SetupHost();
        string? capturedAction = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedAction = action;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/accounts/123");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedAction.Should().Be("DELETE");
    }

    #endregion

    #region Entity Extraction Tests

    [Fact]
    public async Task PostRequest_ShouldExtractEntityTypeFromPath()
    {
        // Arrange
        SetupHost();
        string? capturedEntityType = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedEntityType = entityType;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedEntityType.Should().Be("Accounts");
    }

    [Fact]
    public async Task PutRequest_ShouldExtractEntityIdFromPath()
    {
        // Arrange
        SetupHost();
        string? capturedEntityId = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedEntityId = entityId;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/accounts/456");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedEntityId.Should().Be("456");
    }

    #endregion

    #region Response Capture Tests

    [Fact]
    public async Task PostRequest_ShouldCaptureResponseStatusCode()
    {
        // Arrange
        SetupHost(async context =>
        {
            context.Response.StatusCode = 201;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{\"id\":123}");
        });

        string? capturedChanges = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedChanges = changes;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        capturedChanges.Should().Contain("201");
    }

    [Fact]
    public async Task PostRequest_ShouldCaptureResponseBody()
    {
        // Arrange
        SetupHost(async context =>
        {
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{\"result\":\"success\"}");
        });

        string? capturedChanges = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedChanges = changes;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedChanges.Should().Contain("success");
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task PostRequest_WhenAuditServiceThrows_ShouldNotFailRequest()
    {
        // Arrange
        SetupHost();
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Audit service error"));

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        var response = await _client!.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    #endregion

    #region IP Address Tests

    [Fact]
    public async Task PostRequest_ShouldAttemptToCaptureIpAddress()
    {
        // Arrange
        SetupHost();
        string? capturedIpAddress = null;
        bool auditServiceCalled = false;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedIpAddress = ipAddress;
                    auditServiceCalled = true;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        // TestServer may not provide a remote IP address, so we just verify the audit service was called
        auditServiceCalled.Should().BeTrue();
        // IP address may be null in test environment, which is acceptable
    }

    [Fact]
    public async Task PostRequest_WithXForwardedFor_ShouldUseForwardedIp()
    {
        // Arrange
        SetupHost();
        string? capturedIpAddress = null;
        _auditServiceMock.Setup(s => s.CreateAndLogAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string?, string?, string?, string?, string?, string?, CancellationToken>(
                (action, entityType, entityId, userId, userName, changes, ipAddress, userAgent, correlationId, ct) =>
                {
                    capturedIpAddress = ipAddress;
                })
            .Returns(Task.CompletedTask);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/accounts");
        request.Headers.Add("X-Forwarded-For", "192.168.1.100, 10.0.0.1");
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        // Act
        await _client!.SendAsync(request);

        // Assert
        capturedIpAddress.Should().Be("192.168.1.100");
    }

    #endregion
}

/// <summary>
/// Test authentication handler for simulating authenticated requests.
/// </summary>
public class TestAuthHandler : Microsoft.AspNetCore.Authentication.AuthenticationHandler<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<Microsoft.AspNetCore.Authentication.AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim("sub", "user123"),
            new Claim("name", "Test User"),
            new Claim("account_id", "456"),
            new Claim("holder_name", "John Doe")
        };
        var identity = new ClaimsIdentity(claims, "Test");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new Microsoft.AspNetCore.Authentication.AuthenticationTicket(principal, "Test");

        return Task.FromResult(Microsoft.AspNetCore.Authentication.AuthenticateResult.Success(ticket));
    }
}
