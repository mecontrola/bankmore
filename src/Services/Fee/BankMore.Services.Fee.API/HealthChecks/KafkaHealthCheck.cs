using BankMore.Services.Fee.Infrastructure.Services;
using Confluent.Kafka;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BankMore.Services.Fee.API.HealthChecks;

/// <summary>
/// Health check for Kafka connectivity.
/// </summary>
public class KafkaHealthCheck : IHealthCheck
{
    private readonly KafkaSettings _settings;

    public KafkaHealthCheck(KafkaSettings settings)
    {
        _settings = settings;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var config = new AdminClientConfig
            {
                BootstrapServers = _settings.BootstrapServers
            };

            using var adminClient = new AdminClientBuilder(config).Build();
            var metadata = adminClient.GetMetadata(TimeSpan.FromSeconds(5));

            if (metadata.Brokers.Count > 0)
            {
                return Task.FromResult(HealthCheckResult.Healthy($"Kafka is healthy. Brokers: {metadata.Brokers.Count}"));
            }

            return Task.FromResult(HealthCheckResult.Degraded("No Kafka brokers available"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Kafka connection failed", ex));
        }
    }
}
