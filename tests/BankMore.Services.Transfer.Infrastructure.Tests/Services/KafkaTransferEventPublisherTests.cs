using System.Text.Json;
using BankMore.Services.Transfer.Domain.Events;
using BankMore.Services.Transfer.Infrastructure.Services;
using Confluent.Kafka;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace BankMore.Services.Transfer.Infrastructure.Tests.Services;

/// <summary>
/// Unit tests for KafkaTransferEventPublisher.
/// Tests event publishing to Kafka with graceful error handling.
/// </summary>
/// <remarks>
/// Requirements: 6.2, 10.1, 10.3
/// - 6.2: Publish TransferCompletedEvent to Kafka for fee processing
/// - 10.1: Publish to "transfers-completed" topic
/// - 10.3: Log failures but don't throw (graceful handling)
/// </remarks>
public class KafkaTransferEventPublisherTests
{
    private readonly Mock<IProducer<string, string>> _mockProducer;
    private readonly Mock<ILogger<KafkaTransferEventPublisher>> _mockLogger;
    private readonly KafkaSettings _settings;

    public KafkaTransferEventPublisherTests()
    {
        _mockProducer = new Mock<IProducer<string, string>>();
        _mockLogger = new Mock<ILogger<KafkaTransferEventPublisher>>();
        _settings = new KafkaSettings
        {
            BootstrapServers = "localhost:9092",
            Topics = new KafkaTopics
            {
                TransfersCompleted = "transfers-completed"
            }
        };
    }

    private KafkaTransferEventPublisher CreatePublisher()
    {
        return new KafkaTransferEventPublisher(_mockProducer.Object, _settings, _mockLogger.Object);
    }

    private static TransferCompletedEvent CreateTestEvent(Guid? transferId = null)
    {
        return new TransferCompletedEvent(
            TransferId: transferId ?? Guid.NewGuid(),
            SourceAccountId: Guid.NewGuid(),
            SourceAccountNumber: "12345-6",
            DestinationAccountNumber: "78901-2",
            Amount: 1000.00m,
            Fee: 5.00m,
            CompletedAt: DateTime.UtcNow);
    }

    #region Successful Publishing Tests

    /// <summary>
    /// Tests that TransferCompletedEvent is published to the correct topic.
    /// Requirements: 10.1 - Publish to "transfers-completed" topic
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_ShouldPublishToCorrectTopic()
    {
        // Arrange
        var publisher = CreatePublisher();
        var evt = CreateTestEvent();
        string? capturedTopic = null;

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, Message<string, string>, CancellationToken>((topic, _, _) => capturedTopic = topic)
            .ReturnsAsync(new DeliveryResult<string, string>
            {
                Topic = "transfers-completed",
                Partition = new Partition(0),
                Offset = new Offset(1)
            });

        // Act
        await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        capturedTopic.Should().Be("transfers-completed");
    }

    /// <summary>
    /// Tests that the message key is the transfer ID.
    /// Requirements: 6.2 - Publish TransferCompletedEvent
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_ShouldUseTransferIdAsMessageKey()
    {
        // Arrange
        var publisher = CreatePublisher();
        var transferId = Guid.NewGuid();
        var evt = CreateTestEvent(transferId);
        string? capturedKey = null;

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, Message<string, string>, CancellationToken>((_, msg, _) => capturedKey = msg.Key)
            .ReturnsAsync(new DeliveryResult<string, string>
            {
                Topic = "transfers-completed",
                Partition = new Partition(0),
                Offset = new Offset(1)
            });

        // Act
        await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        capturedKey.Should().Be(transferId.ToString());
    }

    /// <summary>
    /// Tests that the message value contains serialized event data.
    /// Requirements: 6.2 - Publish TransferCompletedEvent with correct data
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_ShouldSerializeEventAsJson()
    {
        // Arrange
        var publisher = CreatePublisher();
        var evt = CreateTestEvent();
        string? capturedValue = null;

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, Message<string, string>, CancellationToken>((_, msg, _) => capturedValue = msg.Value)
            .ReturnsAsync(new DeliveryResult<string, string>
            {
                Topic = "transfers-completed",
                Partition = new Partition(0),
                Offset = new Offset(1)
            });

        // Act
        await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        capturedValue.Should().NotBeNullOrEmpty();
        
        var deserializedEvent = JsonSerializer.Deserialize<TransferCompletedEvent>(
            capturedValue!,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        
        deserializedEvent.Should().NotBeNull();
        deserializedEvent!.TransferId.Should().Be(evt.TransferId);
        deserializedEvent.SourceAccountId.Should().Be(evt.SourceAccountId);
        deserializedEvent.SourceAccountNumber.Should().Be(evt.SourceAccountNumber);
        deserializedEvent.DestinationAccountNumber.Should().Be(evt.DestinationAccountNumber);
        deserializedEvent.Amount.Should().Be(evt.Amount);
        deserializedEvent.Fee.Should().Be(evt.Fee);
    }

    /// <summary>
    /// Tests that successful publishing logs an information message.
    /// Requirements: 6.2 - Publish TransferCompletedEvent
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_WhenSuccessful_ShouldLogInformation()
    {
        // Arrange
        var publisher = CreatePublisher();
        var evt = CreateTestEvent();

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeliveryResult<string, string>
            {
                Topic = "transfers-completed",
                Partition = new Partition(0),
                Offset = new Offset(1)
            });

        // Act
        await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Published TransferCompletedEvent")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Error Handling Tests

    /// <summary>
    /// Tests that ProduceException is caught and logged without throwing.
    /// Requirements: 10.3 - Log failures but don't throw
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_WhenProduceExceptionOccurs_ShouldLogErrorAndNotThrow()
    {
        // Arrange
        var publisher = CreatePublisher();
        var evt = CreateTestEvent();

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ProduceException<string, string>(
                new Error(ErrorCode.BrokerNotAvailable, "Broker not available"),
                new DeliveryResult<string, string>()));

        // Act
        var act = async () => await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        await act.Should().NotThrowAsync();
        
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Failed to publish TransferCompletedEvent")),
                It.IsAny<ProduceException<string, string>>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Tests that generic exceptions are caught and logged without throwing.
    /// Requirements: 10.3 - Log failures but don't throw
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_WhenGenericExceptionOccurs_ShouldLogErrorAndNotThrow()
    {
        // Arrange
        var publisher = CreatePublisher();
        var evt = CreateTestEvent();

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected error"));

        // Act
        var act = async () => await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        await act.Should().NotThrowAsync();
        
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Unexpected error while publishing")),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Tests that cancellation is handled gracefully.
    /// Requirements: 10.3 - Handle failures gracefully
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_WhenCancelled_ShouldLogWarningAndNotThrow()
    {
        // Arrange
        var publisher = CreatePublisher();
        var evt = CreateTestEvent();
        var cts = new CancellationTokenSource();
        cts.Cancel();

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act
        var act = async () => await publisher.PublishTransferCompletedAsync(evt, cts.Token);

        // Assert
        await act.Should().NotThrowAsync();
        
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("was cancelled")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Tests that null event is handled gracefully.
    /// Requirements: 10.3 - Handle failures gracefully
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_WhenEventIsNull_ShouldLogWarningAndNotThrow()
    {
        // Arrange
        var publisher = CreatePublisher();

        // Act
        var act = async () => await publisher.PublishTransferCompletedAsync(null!);

        // Assert
        await act.Should().NotThrowAsync();
        
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("null TransferCompletedEvent")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
        
        _mockProducer.Verify(
            p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region Configuration Tests

    /// <summary>
    /// Tests that default topic name is used when not configured.
    /// Requirements: 10.1 - Publish to "transfers-completed" topic
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_WhenTopicNotConfigured_ShouldUseDefaultTopic()
    {
        // Arrange
        var settingsWithoutTopic = new KafkaSettings
        {
            BootstrapServers = "localhost:9092",
            Topics = null
        };
        var publisher = new KafkaTransferEventPublisher(_mockProducer.Object, settingsWithoutTopic, _mockLogger.Object);
        var evt = CreateTestEvent();
        string? capturedTopic = null;

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, Message<string, string>, CancellationToken>((topic, _, _) => capturedTopic = topic)
            .ReturnsAsync(new DeliveryResult<string, string>
            {
                Topic = "transfers-completed",
                Partition = new Partition(0),
                Offset = new Offset(1)
            });

        // Act
        await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        capturedTopic.Should().Be("transfers-completed");
    }

    /// <summary>
    /// Tests that custom topic name from configuration is used.
    /// Requirements: 10.1 - Configurable topic name
    /// </summary>
    [Fact]
    public async Task PublishTransferCompletedAsync_WhenCustomTopicConfigured_ShouldUseConfiguredTopic()
    {
        // Arrange
        var settingsWithCustomTopic = new KafkaSettings
        {
            BootstrapServers = "localhost:9092",
            Topics = new KafkaTopics
            {
                TransfersCompleted = "custom-transfers-topic"
            }
        };
        var publisher = new KafkaTransferEventPublisher(_mockProducer.Object, settingsWithCustomTopic, _mockLogger.Object);
        var evt = CreateTestEvent();
        string? capturedTopic = null;

        _mockProducer
            .Setup(p => p.ProduceAsync(
                It.IsAny<string>(),
                It.IsAny<Message<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, Message<string, string>, CancellationToken>((topic, _, _) => capturedTopic = topic)
            .ReturnsAsync(new DeliveryResult<string, string>
            {
                Topic = "custom-transfers-topic",
                Partition = new Partition(0),
                Offset = new Offset(1)
            });

        // Act
        await publisher.PublishTransferCompletedAsync(evt);

        // Assert
        capturedTopic.Should().Be("custom-transfers-topic");
    }

    #endregion

    #region Dispose Tests

    /// <summary>
    /// Tests that Dispose flushes and disposes the producer.
    /// </summary>
    [Fact]
    public void Dispose_ShouldFlushAndDisposeProducer()
    {
        // Arrange
        var publisher = CreatePublisher();

        // Act
        publisher.Dispose();

        // Assert
        _mockProducer.Verify(p => p.Flush(It.IsAny<TimeSpan>()), Times.Once);
        _mockProducer.Verify(p => p.Dispose(), Times.Once);
    }

    /// <summary>
    /// Tests that multiple Dispose calls are safe.
    /// </summary>
    [Fact]
    public void Dispose_WhenCalledMultipleTimes_ShouldOnlyDisposeOnce()
    {
        // Arrange
        var publisher = CreatePublisher();

        // Act
        publisher.Dispose();
        publisher.Dispose();
        publisher.Dispose();

        // Assert
        _mockProducer.Verify(p => p.Dispose(), Times.Once);
    }

    #endregion
}
