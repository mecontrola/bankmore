using System.Text.Json;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Shared.Application.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using StackExchange.Redis;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

public class RedisIdempotencyServiceTests
{
    private readonly Mock<IConnectionMultiplexer> _redisMock;
    private readonly Mock<IDatabase> _databaseMock;
    private readonly Mock<ILogger<RedisIdempotencyService>> _loggerMock;
    private readonly RedisIdempotencySettings _validSettings;

    public RedisIdempotencyServiceTests()
    {
        _redisMock = new Mock<IConnectionMultiplexer>();
        _databaseMock = new Mock<IDatabase>(MockBehavior.Loose);
        _loggerMock = new Mock<ILogger<RedisIdempotencyService>>();
        _validSettings = new RedisIdempotencySettings
        {
            ConnectionString = "localhost:6379",
            DatabaseIndex = 0,
            KeyPrefix = "idempotency:",
            DefaultExpiration = TimeSpan.FromHours(24)
        };

        _redisMock.Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
            .Returns(_databaseMock.Object);
        
        // Default setup - retorna true para qualquer StringSetAsync
        _databaseMock.SetReturnsDefault<Task<bool>>(Task.FromResult(true));
    }

    private RedisIdempotencyService CreateService()
    {
        return new RedisIdempotencyService(_redisMock.Object, _loggerMock.Object, _validSettings);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateService()
    {
        var service = CreateService();
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithOptionsWrapper_ShouldCreateService()
    {
        var options = Options.Create(_validSettings);
        var service = new RedisIdempotencyService(_redisMock.Object, _loggerMock.Object, options);
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullRedis_ShouldThrowArgumentNullException()
    {
        var action = () => new RedisIdempotencyService(null!, _loggerMock.Object, _validSettings);
        action.Should().Throw<ArgumentNullException>().WithParameterName("redis");
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        var action = () => new RedisIdempotencyService(_redisMock.Object, null!, _validSettings);
        action.Should().Throw<ArgumentNullException>().WithParameterName("logger");
    }

    [Fact]
    public void Constructor_WithNullSettings_ShouldThrowArgumentNullException()
    {
        var action = () => new RedisIdempotencyService(_redisMock.Object, _loggerMock.Object, (RedisIdempotencySettings)null!);
        action.Should().Throw<ArgumentNullException>().WithParameterName("settings");
    }

    [Fact]
    public void Constructor_WithNullOptions_ShouldThrowArgumentNullException()
    {
        var action = () => new RedisIdempotencyService(_redisMock.Object, _loggerMock.Object, (IOptions<RedisIdempotencySettings>)null!);
        action.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_WithExistingKey_ShouldReturnCachedResult()
    {
        var service = CreateService();
        var key = "test-key-123";
        var expectedResult = new IdempotencyResult
        {
            ResponseBody = "{\"id\":1,\"name\":\"test\"}",
            StatusCode = 200,
            Timestamp = DateTime.UtcNow
        };
        var serialized = JsonSerializer.Serialize(expectedResult, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        _databaseMock.Setup(d => d.StringGetAsync(It.Is<RedisKey>(k => k.ToString() == "idempotency:test-key-123"), It.IsAny<CommandFlags>()))
            .ReturnsAsync(new RedisValue(serialized));

        var result = await service.GetAsync(key);

        result.Should().NotBeNull();
        result!.ResponseBody.Should().Be(expectedResult.ResponseBody);
        result.StatusCode.Should().Be(expectedResult.StatusCode);
    }

    [Fact]
    public async Task GetAsync_WithNonExistingKey_ShouldReturnNull()
    {
        var service = CreateService();
        _databaseMock.Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisValue.Null);

        var result = await service.GetAsync("non-existing-key");
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_WithNullKey_ShouldReturnNull()
    {
        var service = CreateService();
        var result = await service.GetAsync(null!);
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_WithEmptyKey_ShouldReturnNull()
    {
        var service = CreateService();
        var result = await service.GetAsync("");
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_WithWhitespaceKey_ShouldReturnNull()
    {
        var service = CreateService();
        var result = await service.GetAsync("   ");
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_WithInvalidJson_ShouldReturnNull()
    {
        var service = CreateService();
        _databaseMock.Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(new RedisValue("invalid-json"));

        var result = await service.GetAsync("test-key");
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_WithRedisConnectionError_ShouldThrow()
    {
        var service = CreateService();
        _databaseMock.Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection failed"));

        var action = async () => await service.GetAsync("test-key");
        await action.Should().ThrowAsync<RedisConnectionException>();
    }

    [Fact]
    public async Task GetAsync_ShouldUseCorrectKeyPrefix()
    {
        var service = CreateService();
        RedisKey capturedKey = default;

        _databaseMock.Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .Callback<RedisKey, CommandFlags>((k, _) => capturedKey = k)
            .ReturnsAsync(RedisValue.Null);

        await service.GetAsync("my-key");
        capturedKey.ToString().Should().Be("idempotency:my-key");
    }

    [Fact]
    public async Task GetAsync_WithCustomKeyPrefix_ShouldUseCustomPrefix()
    {
        var customSettings = new RedisIdempotencySettings { KeyPrefix = "custom-prefix:" };
        var service = new RedisIdempotencyService(_redisMock.Object, _loggerMock.Object, customSettings);
        RedisKey capturedKey = default;

        _databaseMock.Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .Callback<RedisKey, CommandFlags>((k, _) => capturedKey = k)
            .ReturnsAsync(RedisValue.Null);

        await service.GetAsync("my-key");
        capturedKey.ToString().Should().Be("custom-prefix:my-key");
    }

    #endregion

    #region SetAsync Tests

    [Fact]
    public async Task SetAsync_WithValidParameters_ShouldNotThrow()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("test-key", "{\"success\":true}", 201, TimeSpan.FromHours(24));
        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetAsync_WithNullKey_ShouldThrowArgumentException()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync(null!, "{}", 200, TimeSpan.FromHours(1));
        await action.Should().ThrowAsync<ArgumentException>().WithMessage("*key*");
    }

    [Fact]
    public async Task SetAsync_WithEmptyKey_ShouldThrowArgumentException()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("", "{}", 200, TimeSpan.FromHours(1));
        await action.Should().ThrowAsync<ArgumentException>().WithMessage("*key*");
    }

    [Fact]
    public async Task SetAsync_WithWhitespaceKey_ShouldThrowArgumentException()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("   ", "{}", 200, TimeSpan.FromHours(1));
        await action.Should().ThrowAsync<ArgumentException>().WithMessage("*key*");
    }

    [Fact]
    public async Task SetAsync_WithNullResponseBody_ShouldThrowArgumentNullException()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("key", null!, 200, TimeSpan.FromHours(1));
        await action.Should().ThrowAsync<ArgumentNullException>().WithParameterName("responseBody");
    }

    [Theory]
    [InlineData(99)]
    [InlineData(600)]
    [InlineData(-1)]
    [InlineData(0)]
    public async Task SetAsync_WithInvalidStatusCode_ShouldThrowArgumentOutOfRangeException(int statusCode)
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("key", "{}", statusCode, TimeSpan.FromHours(1));
        await action.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("statusCode");
    }

    [Fact]
    public async Task SetAsync_WithZeroExpiration_ShouldThrowArgumentOutOfRangeException()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("key", "{}", 200, TimeSpan.Zero);
        await action.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("expiration");
    }

    [Fact]
    public async Task SetAsync_WithNegativeExpiration_ShouldThrowArgumentOutOfRangeException()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("key", "{}", 200, TimeSpan.FromHours(-1));
        await action.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("expiration");
    }

    [Theory]
    [InlineData(100)]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(204)]
    [InlineData(301)]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(404)]
    [InlineData(500)]
    [InlineData(599)]
    public async Task SetAsync_WithValidStatusCodes_ShouldSucceed(int statusCode)
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("key", "{}", statusCode, TimeSpan.FromHours(1));
        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetAsync_With24HourExpiration_ShouldNotThrow()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("key", "{}", 200, TimeSpan.FromHours(24));
        await action.Should().NotThrowAsync();
    }

    #endregion

    #region Settings Tests

    [Fact]
    public void RedisIdempotencySettings_DefaultValues_ShouldBeCorrect()
    {
        var settings = new RedisIdempotencySettings();
        settings.ConnectionString.Should().Be("localhost:6379");
        settings.DatabaseIndex.Should().Be(0);
        settings.KeyPrefix.Should().Be("idempotency:");
        settings.DefaultExpiration.Should().Be(TimeSpan.FromHours(24));
    }

    [Fact]
    public void DefaultKeyPrefix_ShouldBeIdempotency()
    {
        RedisIdempotencyService.DefaultKeyPrefix.Should().Be("idempotency:");
    }

    [Fact]
    public void DefaultExpiration_ShouldBe24Hours()
    {
        RedisIdempotencyService.DefaultExpiration.Should().Be(TimeSpan.FromHours(24));
    }

    #endregion

    #region IdempotencyResult Tests

    [Fact]
    public void IdempotencyResult_DefaultValues_ShouldBeCorrect()
    {
        var result = new IdempotencyResult();
        result.ResponseBody.Should().BeEmpty();
        result.StatusCode.Should().Be(0);
        result.Timestamp.Should().Be(default);
    }

    [Fact]
    public void IdempotencyResult_ShouldBeSerializable()
    {
        var result = new IdempotencyResult
        {
            ResponseBody = "{\"test\":true}",
            StatusCode = 201,
            Timestamp = DateTime.UtcNow
        };

        var json = JsonSerializer.Serialize(result);
        var deserialized = JsonSerializer.Deserialize<IdempotencyResult>(json);

        deserialized.Should().NotBeNull();
        deserialized!.ResponseBody.Should().Be(result.ResponseBody);
        deserialized.StatusCode.Should().Be(result.StatusCode);
    }

    #endregion

    #region Integration-like Tests

    [Fact]
    public async Task SetAsync_WithEmptyResponseBody_ShouldSucceed()
    {
        var service = CreateService();
        var action = async () => await service.SetAsync("key", "", 204, TimeSpan.FromHours(1));
        await action.Should().NotThrowAsync();
    }

    #endregion
}
