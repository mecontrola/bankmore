using System.Text.Json;
using BankMore.Services.Fee.Domain.Repositories;
using BankMore.Services.Fee.Domain.ValueObjects;
using Confluent.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BankMore.Services.Fee.Infrastructure.Services;

/// <summary>
/// Background service that consumes TransferCompletedEvent from Kafka and processes fees.
/// </summary>
public class FeeProcessorService : BackgroundService
{
    private readonly IConsumer<string, string> _consumer;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FeeProcessorService> _logger;
    private readonly KafkaSettings _settings;

    public FeeProcessorService(
        IConsumer<string, string> consumer,
        IServiceScopeFactory scopeFactory,
        ILogger<FeeProcessorService> logger,
        KafkaSettings settings)
    {
        _consumer = consumer;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _settings = settings;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Fee Processor Service starting, subscribing to topic: {Topic}", _settings.Topics.TransfersCompleted);
        
        _consumer.Subscribe(_settings.Topics.TransfersCompleted);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var consumeResult = _consumer.Consume(TimeSpan.FromSeconds(1));
                
                if (consumeResult != null)
                {
                    _logger.LogInformation("Received message from Kafka: {Key}", consumeResult.Message.Key);
                    await ProcessEventAsync(consumeResult.Message.Value, stoppingToken);
                    _consumer.Commit(consumeResult);
                }
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Error consuming Kafka message");
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in Fee Processor Service");
            }
        }

        _consumer.Close();
        _logger.LogInformation("Fee Processor Service stopped");
    }

    private async Task ProcessEventAsync(string messageValue, CancellationToken ct)
    {
        TransferCompletedEvent? evt;
        try
        {
            evt = JsonSerializer.Deserialize<TransferCompletedEvent>(messageValue, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize TransferCompletedEvent: {Message}", messageValue);
            return;
        }

        if (evt == null)
        {
            _logger.LogWarning("Deserialized event is null");
            return;
        }

        _logger.LogInformation("Processing fee for transfer {TransferId}, amount: {Fee}", evt.TransferId, evt.Fee);

        using var scope = _scopeFactory.CreateScope();
        var feeRepository = scope.ServiceProvider.GetRequiredService<IFeeRepository>();
        var accountClient = scope.ServiceProvider.GetRequiredService<ICurrentAccountClient>();

        // Check idempotency - skip if fee already exists
        if (await feeRepository.ExistsAsync(evt.TransferId, ct))
        {
            _logger.LogInformation("Fee already exists for transfer {TransferId}, skipping", evt.TransferId);
            return;
        }

        // Apply fee via Current Account API
        var requestId = $"fee-{evt.TransferId}";
        var success = await accountClient.DebitAccountAsync(evt.SourceAccountId, evt.Fee, requestId, ct);

        if (success)
        {
            var fee = Domain.Entities.Fee.Create(
                evt.TransferId,
                evt.SourceAccountId,
                Money.Create(evt.Fee));

            await feeRepository.AddAsync(fee, ct);
            _logger.LogInformation("Fee applied successfully for transfer {TransferId}, account {AccountId}", evt.TransferId, evt.SourceAccountId);
        }
        else
        {
            _logger.LogError("Failed to apply fee for transfer {TransferId}, account {AccountId}. Event data: {@Event}",
                evt.TransferId, evt.SourceAccountId, evt);
        }
    }
}
