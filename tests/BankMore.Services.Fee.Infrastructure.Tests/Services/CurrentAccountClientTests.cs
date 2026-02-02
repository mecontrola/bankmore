using System.Net;
using System.Net.Http.Json;
using BankMore.Services.Fee.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Xunit;

namespace BankMore.Services.Fee.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for CurrentAccountClient.
/// </summary>
public class CurrentAccountClientTests
{
    private readonly Mock<ILogger<CurrentAccountClient>> _loggerMock;

    public CurrentAccountClientTests()
    {
        _loggerMock = new Mock<ILogger<CurrentAccountClient>>();
    }

    [Fact]
    public async Task DebitAccountAsync_WhenSuccessful_ShouldReturnTrue()
    {
        // Arrange
        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Created
            });

        var httpClient = new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("http://localhost:5001")
        };

        var client = new CurrentAccountClient(httpClient, _loggerMock.Object);

        // Act
        var result = await client.DebitAccountAsync(Guid.NewGuid(), 10m, "test-request");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DebitAccountAsync_WhenFailed_ShouldReturnFalse()
    {
        // Arrange
        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.BadRequest
            });

        var httpClient = new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("http://localhost:5001")
        };

        var client = new CurrentAccountClient(httpClient, _loggerMock.Object);

        // Act
        var result = await client.DebitAccountAsync(Guid.NewGuid(), 10m, "test-request");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DebitAccountAsync_WhenException_ShouldReturnFalse()
    {
        // Arrange
        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection failed"));

        var httpClient = new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("http://localhost:5001")
        };

        var client = new CurrentAccountClient(httpClient, _loggerMock.Object);

        // Act
        var result = await client.DebitAccountAsync(Guid.NewGuid(), 10m, "test-request");

        // Assert
        result.Should().BeFalse();
    }
}
