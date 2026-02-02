using System.Text.Json;
using BankMore.Services.Transfer.Domain.Events;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// Kafka-based implementation of ITransferEventPublisher.
/// Publishes transfer events to Kafka topics for downstream processing.
/// </summary>
public class KafkaTransferEventPublisher : ITransferEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaTransferEventPublisher> _logger;
    private readonly KafkaSettings _settings;
    private const string DefaultTopicName = "transfers-completed";
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the KafkaTransferEventPublisher class.
    /// </summary>
    /// <param name="options">Kafka configuration settings.</param>
    /// <param name="logger">Logger instance.</param>
    public KafkaTransferEventPublisher(
        IOptions<KafkaSettings> options,
        ILogger<KafkaTransferEventPublisher> logger)
    {
        _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var config = BuildProducerConfig();
        _producer = new ProducerBuilder<string, string>(config).Build();

        _logger.LogInformation(
            "KafkaTransferEventPublisher initialized with bootstrap servers: {BootstrapServers}",
            _settings.BootstrapServers);
    }

    /// <summary>
    /// Internal constructor for testing purposes.
    /// </summary>
    /// <param name="producer">The Kafka producer instance.</param>
    /// <param name="settings">Kafka configuration settings.</param>
    /// <param name="logger">Logger instance.</param>
    internal KafkaTransferEventPublisher(
        IProducer<string, string> producer,
        KafkaSettings settings,
        ILogger<KafkaTransferEventPublisher> logger)
    {
        _producer = producer ?? throw new ArgumentNullException(nameof(producer));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task PublishTransferCompletedAsync(TransferCompletedEvent evt, CancellationToken ct = default)
    {
        if (evt == null)
        {
            _logger.LogWarning("Attempted to publish null TransferCompletedEvent");
            return;
        }

        var topicName = _settings.Topics?.TransfersCompleted ?? DefaultTopicName;

        try
        {
            var message = new Message<string, string>
            {
                Key = evt.TransferId.ToString(),
                Value = JsonSerializer.Serialize(evt, JsonSerializerOptions)
            };

            var deliveryResult = await _producer.ProduceAsync(topicName, message, ct);

            _logger.LogInformation(
                "Published TransferCompletedEvent for {TransferId} to topic {Topic} at partition {Partition} offset {Offset}",
                evt.TransferId,
                topicName,
                deliveryResult.Partition.Value,
                deliveryResult.Offset.Value);
        }
        catch (ProduceException<string, string> ex)
        {
            // Log the error but don't throw - transfer is already completed
            // Requirements 10.3: IF Kafka publishing fails, THEN THE Transfer_Service SHALL log the failure but not rollback the transfer
            _logger.LogError(
                ex,
                "Failed to publish TransferCompletedEvent for {TransferId} to topic {Topic}. Error: {Error}",
                evt.TransferId,
                topicName,
                ex.Error.Reason);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            _logger.LogWarning(
                "Publishing TransferCompletedEvent for {TransferId} was cancelled",
                evt.TransferId);
        }
        catch (Exception ex)
        {
            // Catch any other unexpected exceptions
            // Log but don't throw to ensure transfer completion is not affected
            _logger.LogError(
                ex,
                "Unexpected error while publishing TransferCompletedEvent for {TransferId}",
                evt.TransferId);
        }
    }

    /// <summary>
    /// Disposes the Kafka producer resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Disposes managed resources.
    /// </summary>
    /// <param name="disposing">True if disposing managed resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            try
            {
                // Flush any pending messages before disposing
                _producer.Flush(TimeSpan.FromSeconds(5));
                _producer.Dispose();
                _logger.LogInformation("KafkaTransferEventPublisher disposed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error while disposing KafkaTransferEventPublisher");
            }
        }

        _disposed = true;
    }

    private ProducerConfig BuildProducerConfig()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = _settings.BootstrapServers,
            Acks = Acks.All, // Ensure durability
            EnableIdempotence = true, // Prevent duplicate messages
            MessageSendMaxRetries = 3,
            RetryBackoffMs = 100,
            LingerMs = 5, // Small batching for better throughput
        };

        // Configure security if SASL is enabled
        if (!string.IsNullOrEmpty(_settings.SecurityProtocol))
        {
            config.SecurityProtocol = ParseSecurityProtocol(_settings.SecurityProtocol);
        }

        if (!string.IsNullOrEmpty(_settings.SaslMechanism))
        {
            config.SaslMechanism = ParseSaslMechanism(_settings.SaslMechanism);
            config.SaslUsername = _settings.SaslUsername;
            config.SaslPassword = _settings.SaslPassword;
        }

        return config;
    }

    private static SecurityProtocol ParseSecurityProtocol(string protocol)
    {
        return protocol?.ToLowerInvariant() switch
        {
            "plaintext" => SecurityProtocol.Plaintext,
            "ssl" => SecurityProtocol.Ssl,
            "saslplaintext" or "sasl_plaintext" => SecurityProtocol.SaslPlaintext,
            "saslssl" or "sasl_ssl" => SecurityProtocol.SaslSsl,
            _ => SecurityProtocol.Plaintext
        };
    }

    private static SaslMechanism ParseSaslMechanism(string mechanism)
    {
        return mechanism?.ToLowerInvariant() switch
        {
            "plain" => SaslMechanism.Plain,
            "scram-sha-256" or "scramsha256" => SaslMechanism.ScramSha256,
            "scram-sha-512" or "scramsha512" => SaslMechanism.ScramSha512,
            "oauthbearer" => SaslMechanism.OAuthBearer,
            _ => SaslMechanism.Plain
        };
    }

    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };
}
