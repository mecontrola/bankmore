namespace BankMore.Services.Fee.Infrastructure.Services;

/// <summary>
/// Kafka configuration settings.
/// </summary>
public class KafkaSettings
{
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string GroupId { get; set; } = "fee-processor-group";
    public KafkaTopics Topics { get; set; } = new();
}

public class KafkaTopics
{
    public string TransfersCompleted { get; set; } = "transfers-completed";
}
