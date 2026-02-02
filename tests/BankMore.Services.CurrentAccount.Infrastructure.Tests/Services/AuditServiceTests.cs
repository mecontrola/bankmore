using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace BankMore.Services.CurrentAccount.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for AuditService.
/// Tests verify audit log persistence, retrieval, and signature verification.
/// Requirements: 11.4, 11.5
/// </summary>
public class AuditServiceTests : IDisposable
{
    private readonly BankMoreWriteDbContext _dbContext;
    private readonly Mock<ILogger<AuditService>> _loggerMock;
    private readonly AuditServiceSettings _validSettings;
    private readonly AuditService _service;

    public AuditServiceTests()
    {
        var options = new DbContextOptionsBuilder<BankMoreWriteDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new BankMoreWriteDbContext(options);
        _loggerMock = new Mock<ILogger<AuditService>>();
        _validSettings = new AuditServiceSettings
        {
            SigningSecret = "ThisIsAVerySecureSecretKeyForTestingPurposes123!",
            RetentionYears = 7
        };
        _service = new AuditService(_dbContext, _loggerMock.Object, _validSettings);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    private static AuditLog CreateValidAuditLog(string signingSecret)
    {
        return AuditLog.Create(
            action: "CREATE",
            entityType: "CurrentAccount",
            entityId: "123",
            userId: "user-456",
            userName: "John Doe",
            changes: "{\"name\": \"John Doe\"}",
            ipAddress: "192.168.1.1",
            userAgent: "Mozilla/5.0",
            correlationId: Guid.NewGuid().ToString(),
            signingSecret: signingSecret);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateService()
    {
        // Act
        var service = new AuditService(_dbContext, _loggerMock.Object, _validSettings);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithOptionsWrapper_ShouldCreateService()
    {
        // Arrange
        var options = Options.Create(_validSettings);

        // Act
        var service = new AuditService(_dbContext, _loggerMock.Object, options);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullDbContext_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new AuditService(null!, _loggerMock.Object, _validSettings);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new AuditService(_dbContext, null!, _validSettings);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullSettings_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new AuditService(_dbContext, _loggerMock.Object, (AuditServiceSettings)null!);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WithNullOptions_ShouldThrowArgumentNullException()
    {
        // Act
        var action = () => new AuditService(_dbContext, _loggerMock.Object, (IOptions<AuditServiceSettings>)null!);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region LogAsync Tests

    [Fact]
    public async Task LogAsync_WithValidAuditLog_ShouldPersistToDatabase()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);

        // Act
        await _service.LogAsync(auditLog);

        // Assert
        var persisted = await _dbContext.AuditLogs.FirstOrDefaultAsync();
        persisted.Should().NotBeNull();
        persisted!.Action.Should().Be(auditLog.Action);
        persisted.EntityType.Should().Be(auditLog.EntityType);
        persisted.EntityId.Should().Be(auditLog.EntityId);
        persisted.UserId.Should().Be(auditLog.UserId);
        persisted.UserName.Should().Be(auditLog.UserName);
        persisted.Changes.Should().Be(auditLog.Changes);
        persisted.IpAddress.Should().Be(auditLog.IpAddress);
        persisted.UserAgent.Should().Be(auditLog.UserAgent);
        persisted.CorrelationId.Should().Be(auditLog.CorrelationId);
        persisted.Signature.Should().Be(auditLog.Signature);
    }

    [Fact]
    public async Task LogAsync_WithValidAuditLog_ShouldAssignId()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);

        // Act
        await _service.LogAsync(auditLog);

        // Assert
        auditLog.Id.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task LogAsync_WithNullAuditLog_ShouldThrowArgumentNullException()
    {
        // Act
        var action = async () => await _service.LogAsync(null!);

        // Assert
        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task LogAsync_MultipleLogs_ShouldPersistAll()
    {
        // Arrange
        var auditLog1 = CreateValidAuditLog(_validSettings.SigningSecret);
        var auditLog2 = CreateValidAuditLog(_validSettings.SigningSecret);
        var auditLog3 = CreateValidAuditLog(_validSettings.SigningSecret);

        // Act
        await _service.LogAsync(auditLog1);
        await _service.LogAsync(auditLog2);
        await _service.LogAsync(auditLog3);

        // Assert
        var count = await _dbContext.AuditLogs.CountAsync();
        count.Should().Be(3);
    }

    #endregion

    #region GetAuditTrailAsync Tests

    [Fact]
    public async Task GetAuditTrailAsync_WithMatchingEntityTypeAndId_ShouldReturnAuditLogs()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Act
        var result = await _service.GetAuditTrailAsync(auditLog.EntityType, auditLog.EntityId);

        // Assert
        result.Should().HaveCount(1);
        result.First().Id.Should().Be(auditLog.Id);
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithNoMatchingLogs_ShouldReturnEmptyCollection()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Act
        var result = await _service.GetAuditTrailAsync("NonExistent", "999");

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithDateRange_ShouldFilterByStartDate()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Act
        var result = await _service.GetAuditTrailAsync(
            auditLog.EntityType,
            auditLog.EntityId,
            startDate: DateTime.UtcNow.AddHours(-1));

        // Assert
        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithDateRange_ShouldFilterByEndDate()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Act
        var result = await _service.GetAuditTrailAsync(
            auditLog.EntityType,
            auditLog.EntityId,
            endDate: DateTime.UtcNow.AddHours(1));

        // Assert
        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithDateRange_ShouldExcludeOutOfRangeLogs()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Act
        var result = await _service.GetAuditTrailAsync(
            auditLog.EntityType,
            auditLog.EntityId,
            startDate: DateTime.UtcNow.AddHours(1));

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithMultipleLogs_ShouldReturnOrderedByTimestampDescending()
    {
        // Arrange
        var entityType = "CurrentAccount";
        var entityId = "123";

        var auditLog1 = AuditLog.Create("CREATE", entityType, entityId, "user1", "User 1", null, null, null, null, _validSettings.SigningSecret);
        await _service.LogAsync(auditLog1);

        await Task.Delay(10); // Ensure different timestamps

        var auditLog2 = AuditLog.Create("UPDATE", entityType, entityId, "user1", "User 1", null, null, null, null, _validSettings.SigningSecret);
        await _service.LogAsync(auditLog2);

        await Task.Delay(10);

        var auditLog3 = AuditLog.Create("DELETE", entityType, entityId, "user1", "User 1", null, null, null, null, _validSettings.SigningSecret);
        await _service.LogAsync(auditLog3);

        // Act
        var result = (await _service.GetAuditTrailAsync(entityType, entityId)).ToList();

        // Assert
        result.Should().HaveCount(3);
        result[0].Action.Should().Be("DELETE");
        result[1].Action.Should().Be("UPDATE");
        result[2].Action.Should().Be("CREATE");
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithNullEntityType_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.GetAuditTrailAsync(null!, "123");

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithEmptyEntityType_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.GetAuditTrailAsync("", "123");

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithNullEntityId_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.GetAuditTrailAsync("CurrentAccount", null!);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetAuditTrailAsync_WithEmptyEntityId_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.GetAuditTrailAsync("CurrentAccount", "");

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    #endregion

    #region VerifySignatureAsync Tests

    [Fact]
    public async Task VerifySignatureAsync_WithValidSignature_ShouldReturnTrue()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Act
        var result = await _service.VerifySignatureAsync(auditLog.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task VerifySignatureAsync_WithNonExistentId_ShouldReturnFalse()
    {
        // Act
        var result = await _service.VerifySignatureAsync(999);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task VerifySignatureAsync_WithTamperedData_ShouldReturnFalse()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Tamper with the data directly in the database
        auditLog.Action = "TAMPERED";
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _service.VerifySignatureAsync(auditLog.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task VerifySignatureAsync_WithTamperedData_ShouldLogCriticalAlert()
    {
        // Arrange
        var auditLog = CreateValidAuditLog(_validSettings.SigningSecret);
        await _service.LogAsync(auditLog);

        // Tamper with the data directly in the database
        auditLog.Action = "TAMPERED";
        await _dbContext.SaveChangesAsync();

        // Act
        await _service.VerifySignatureAsync(auditLog.Id);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Critical,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("TAMPERING DETECTED")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task VerifySignatureAsync_WithDifferentSigningSecret_ShouldReturnFalse()
    {
        // Arrange
        var differentSecret = "DifferentSecretKeyForTestingPurposes123!";
        var auditLog = CreateValidAuditLog(differentSecret);
        await _dbContext.AuditLogs.AddAsync(auditLog);
        await _dbContext.SaveChangesAsync();

        // Act - verify with the service's secret (different from the one used to create the log)
        var result = await _service.VerifySignatureAsync(auditLog.Id);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region CreateAndLogAsync Tests

    [Fact]
    public async Task CreateAndLogAsync_WithValidParameters_ShouldCreateAndPersistAuditLog()
    {
        // Arrange
        var action = "CREATE";
        var entityType = "CurrentAccount";
        var entityId = "123";
        var userId = "user-456";
        var userName = "John Doe";
        var changes = "{\"name\": \"John Doe\"}";
        var ipAddress = "192.168.1.1";
        var userAgent = "Mozilla/5.0";
        var correlationId = Guid.NewGuid().ToString();

        // Act
        var result = await _service.CreateAndLogAsync(
            action, entityType, entityId, userId, userName,
            changes, ipAddress, userAgent, correlationId);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.Action.Should().Be(action);
        result.EntityType.Should().Be(entityType);
        result.EntityId.Should().Be(entityId);
        result.UserId.Should().Be(userId);
        result.UserName.Should().Be(userName);
        result.Changes.Should().Be(changes);
        result.IpAddress.Should().Be(ipAddress);
        result.UserAgent.Should().Be(userAgent);
        result.CorrelationId.Should().Be(correlationId);
        result.Signature.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task CreateAndLogAsync_ShouldGenerateValidSignature()
    {
        // Arrange & Act
        var result = await _service.CreateAndLogAsync(
            "CREATE", "CurrentAccount", "123",
            "user-456", "John Doe", null, null, null, null);

        // Assert
        var isValid = await _service.VerifySignatureAsync(result.Id);
        isValid.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAndLogAsync_WithNullOptionalParameters_ShouldSucceed()
    {
        // Act
        var result = await _service.CreateAndLogAsync(
            "CREATE", "CurrentAccount", "123",
            null, null, null, null, null, null);

        // Assert
        result.Should().NotBeNull();
        result.UserId.Should().BeNull();
        result.UserName.Should().BeNull();
        result.Changes.Should().BeNull();
        result.IpAddress.Should().BeNull();
        result.UserAgent.Should().BeNull();
        result.CorrelationId.Should().BeNull();
    }

    [Fact]
    public async Task CreateAndLogAsync_WithNullAction_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.CreateAndLogAsync(
            null!, "CurrentAccount", "123",
            null, null, null, null, null, null);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateAndLogAsync_WithEmptyAction_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.CreateAndLogAsync(
            "", "CurrentAccount", "123",
            null, null, null, null, null, null);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateAndLogAsync_WithNullEntityType_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.CreateAndLogAsync(
            "CREATE", null!, "123",
            null, null, null, null, null, null);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateAndLogAsync_WithEmptyEntityType_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.CreateAndLogAsync(
            "CREATE", "", "123",
            null, null, null, null, null, null);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateAndLogAsync_WithNullEntityId_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.CreateAndLogAsync(
            "CREATE", "CurrentAccount", null!,
            null, null, null, null, null, null);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateAndLogAsync_WithEmptyEntityId_ShouldThrowArgumentException()
    {
        // Act
        var action = async () => await _service.CreateAndLogAsync(
            "CREATE", "CurrentAccount", "",
            null, null, null, null, null, null);

        // Assert
        await action.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateAndLogAsync_ShouldSetTimestampToCurrentUtcTime()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow;

        // Act
        var result = await _service.CreateAndLogAsync(
            "CREATE", "CurrentAccount", "123",
            null, null, null, null, null, null);

        var afterCreation = DateTime.UtcNow;

        // Assert
        result.Timestamp.Should().BeOnOrAfter(beforeCreation);
        result.Timestamp.Should().BeOnOrBefore(afterCreation);
    }

    #endregion

    #region AuditServiceSettings Tests

    [Fact]
    public void AuditServiceSettings_DefaultValues_ShouldBeCorrect()
    {
        // Act
        var settings = new AuditServiceSettings();

        // Assert
        settings.SigningSecret.Should().BeEmpty();
        settings.RetentionYears.Should().Be(7);
    }

    #endregion
}
