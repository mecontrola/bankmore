namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// Configuration settings for Kafka connection and topics.
/// </summary>
public class KafkaSettings
{
    /// <summary>
    /// The configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "Kafka";

    /// <summary>
    /// Gets or sets the Kafka bootstrap servers connection string.
    /// </summary>
    public string BootstrapServers { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the security protocol (e.g., "Plaintext", "SaslPlaintext", "Ssl", "SaslSsl").
    /// </summary>
    public string? SecurityProtocol { get; set; }

    /// <summary>
    /// Gets or sets the SASL mechanism (e.g., "Plain", "ScramSha256", "ScramSha512").
    /// </summary>
    public string? SaslMechanism { get; set; }

    /// <summary>
    /// Gets or sets the SASL username for authentication.
    /// </summary>
    public string? SaslUsername { get; set; }

    /// <summary>
    /// Gets or sets the SASL password for authentication.
    /// </summary>
    public string? SaslPassword { get; set; }

    /// <summary>
    /// Gets or sets the topic configuration.
    /// </summary>
    public KafkaTopics? Topics { get; set; }
}

/// <summary>
/// Configuration for Kafka topic names.
/// </summary>
public class KafkaTopics
{
    /// <summary>
    /// Gets or sets the topic name for transfer completed events.
    /// Default: "transfers-completed"
    /// </summary>
    public string TransfersCompleted { get; set; } = "transfers-completed";
}
