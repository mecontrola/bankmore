using BankMore.Services.Transfer.Domain.Events;

namespace BankMore.Services.Transfer.Infrastructure.Services;

/// <summary>
/// Interface for publishing transfer-related events to external messaging systems.
/// </summary>
public interface ITransferEventPublisher
{
    /// <summary>
    /// Publishes a TransferCompletedEvent to the messaging system.
    /// </summary>
    /// <param name="evt">The transfer completed event to publish.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// Implementations should handle publishing failures gracefully by logging
    /// the error but not throwing exceptions, as the transfer is already completed.
    /// </remarks>
    Task PublishTransferCompletedAsync(TransferCompletedEvent evt, CancellationToken ct = default);
}
