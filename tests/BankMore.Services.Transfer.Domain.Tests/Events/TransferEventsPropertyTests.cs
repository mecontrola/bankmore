using BankMore.Services.Transfer.Domain.Events;
using BankMore.Services.Transfer.Domain.ValueObjects;
using FluentAssertions;
using FsCheck.Xunit;
using TransferAggregate = BankMore.Services.Transfer.Domain.Aggregates.Transfer;

namespace BankMore.Services.Transfer.Domain.Tests.Events;

/// <summary>
/// Feature: transfer-api, Property Tests for Domain Events
/// 
/// Property 12: Event Publishing with Correct Data
/// For any successfully completed transfer, a TransferCompletedEvent SHALL be published containing:
/// transferId, sourceAccountId, sourceAccountNumber, destinationAccountNumber, amount, fee, and timestamp.
/// All values SHALL match the transfer record.
/// 
/// **Validates: Requirements 6.2, 10.1, 10.2**
/// </summary>
public class TransferEventsPropertyTests
{
    #region Helper Methods

    /// <summary>
    /// Generates a valid source account ID from byte inputs.
    /// </summary>
    private static Guid GenerateSourceAccountId(byte d1, byte d2, byte d3, byte d4)
    {
        var bytes = new byte[16];
        bytes[0] = d1;
        bytes[1] = d2;
        bytes[2] = d3;
        bytes[3] = d4;
        bytes[4] = (byte)(d1 ^ d2);
        bytes[5] = (byte)(d2 ^ d3);
        bytes[6] = (byte)(d3 ^ d4);
        bytes[7] = (byte)(d4 ^ d1);
        bytes[8] = (byte)(d1 + 1);
        bytes[9] = (byte)(d2 + 1);
        bytes[10] = (byte)(d3 + 1);
        bytes[11] = (byte)(d4 + 1);
        bytes[12] = d1;
        bytes[13] = d2;
        bytes[14] = d3;
        bytes[15] = d4;
        return new Guid(bytes);
    }

    /// <summary>
    /// Generates a valid source account number from byte inputs.
    /// Format: XXXX-XXXXX
    /// </summary>
    private static string GenerateSourceAccountNumber(byte d1, byte d2)
    {
        var prefix = ((d1 % 9000) + 1000).ToString();
        var suffix = ((d2 * 100 + d1) % 90000 + 10000).ToString();
        return $"{prefix}-{suffix}";
    }

    /// <summary>
    /// Generates a valid destination account number from byte inputs.
    /// Format: XXXX-XXXXX
    /// </summary>
    private static string GenerateDestinationAccountNumber(byte d1, byte d2)
    {
        var prefix = ((d2 % 9000) + 1000).ToString();
        var suffix = ((d1 * 100 + d2) % 90000 + 10000).ToString();
        return $"{prefix}-{suffix}";
    }

    /// <summary>
    /// Generates a positive Money amount from byte inputs.
    /// </summary>
    private static Money GeneratePositiveAmount(byte d1, byte d2)
    {
        // Generate a positive amount between 0.01 and ~200
        var amount = (d1 % 100) + (d2 % 100) / 100m + 0.01m;
        return Money.Create(amount);
    }

    /// <summary>
    /// Generates a fee amount from byte inputs.
    /// </summary>
    private static Money GenerateFeeAmount(byte d1)
    {
        // Generate a fee between 0.01 and ~10
        var fee = (d1 % 10) + 0.01m;
        return Money.Create(fee);
    }

    /// <summary>
    /// Generates a non-empty request ID from byte inputs.
    /// </summary>
    private static string GenerateRequestId(byte d1, byte d2)
    {
        return $"REQ-{d1:X2}{d2:X2}-{DateTime.UtcNow.Ticks % 10000:D4}";
    }

    /// <summary>
    /// Creates a valid Transfer in Pending status from byte inputs.
    /// </summary>
    private static TransferAggregate CreateValidPendingTransfer(byte d1, byte d2, byte d3, byte d4)
    {
        var sourceAccountId = GenerateSourceAccountId(d1, d2, d3, d4);
        var sourceAccountNumber = GenerateSourceAccountNumber(d1, d2);
        var destinationAccountNumber = GenerateDestinationAccountNumber(d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var fee = GenerateFeeAmount(d3);
        var requestId = GenerateRequestId(d1, d4);

        return TransferAggregate.Create(
            sourceAccountId,
            sourceAccountNumber,
            destinationAccountNumber,
            amount,
            fee,
            requestId);
    }

    #endregion

    #region Property 12: Event Publishing with Correct Data - TransferCompletedEvent

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, a TransferCompletedEvent SHALL be published.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool CompletedTransfer_ShouldPublish_TransferCompletedEvent(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // Clear any events from creation
        transfer.ClearDomainEvents();
        
        // Mark as completed
        transfer.MarkAsCompleted();
        
        // Verify a TransferCompletedEvent was published
        return transfer.DomainEvents.Any(e => e is TransferCompletedEvent);
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent SHALL contain
    /// the correct transferId matching the transfer record.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_TransferId_ShouldMatchTransferRecord(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && completedEvent.TransferId == transfer.TransferId;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent SHALL contain
    /// the correct sourceAccountId matching the transfer record.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_SourceAccountId_ShouldMatchTransferRecord(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && completedEvent.SourceAccountId == transfer.SourceAccountId;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent SHALL contain
    /// the correct sourceAccountNumber matching the transfer record.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_SourceAccountNumber_ShouldMatchTransferRecord(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && completedEvent.SourceAccountNumber == transfer.SourceAccountNumber;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent SHALL contain
    /// the correct destinationAccountNumber matching the transfer record.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_DestinationAccountNumber_ShouldMatchTransferRecord(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && completedEvent.DestinationAccountNumber == transfer.DestinationAccountNumber;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent SHALL contain
    /// the correct amount matching the transfer record.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_Amount_ShouldMatchTransferRecord(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && completedEvent.Amount == transfer.Amount.Amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent SHALL contain
    /// the correct fee matching the transfer record.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_Fee_ShouldMatchTransferRecord(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && completedEvent.Fee == transfer.Fee.Amount;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent SHALL contain
    /// a valid timestamp (CompletedAt) that is not default.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_Timestamp_ShouldBeValid(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        
        var beforeCompletion = DateTime.UtcNow;
        transfer.MarkAsCompleted();
        var afterCompletion = DateTime.UtcNow;
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && 
               completedEvent.CompletedAt != default &&
               completedEvent.CompletedAt >= beforeCompletion &&
               completedEvent.CompletedAt <= afterCompletion;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, the TransferCompletedEvent's OccurredOn
    /// property SHALL equal the CompletedAt timestamp.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_OccurredOn_ShouldEqualCompletedAt(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        return completedEvent != null && completedEvent.OccurredOn == completedEvent.CompletedAt;
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, ALL required fields in the TransferCompletedEvent
    /// SHALL match the corresponding values in the transfer record.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool TransferCompletedEvent_AllFields_ShouldMatchTransferRecord(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEvent = transfer.DomainEvents.OfType<TransferCompletedEvent>().FirstOrDefault();
        
        if (completedEvent == null)
            return false;
        
        return completedEvent.TransferId == transfer.TransferId &&
               completedEvent.SourceAccountId == transfer.SourceAccountId &&
               completedEvent.SourceAccountNumber == transfer.SourceAccountNumber &&
               completedEvent.DestinationAccountNumber == transfer.DestinationAccountNumber &&
               completedEvent.Amount == transfer.Amount.Amount &&
               completedEvent.Fee == transfer.Fee.Amount &&
               completedEvent.CompletedAt != default;
    }

    #endregion

    #region Property 12: Event Publishing - Only on Successful Completion

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any transfer that is marked as failed, NO TransferCompletedEvent SHALL be published.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool FailedTransfer_ShouldNotPublish_TransferCompletedEvent(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsFailed("Test failure");
        
        return !transfer.DomainEvents.Any(e => e is TransferCompletedEvent);
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any transfer that is marked as rolled back, NO TransferCompletedEvent SHALL be published.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool RolledBackTransfer_ShouldNotPublish_TransferCompletedEvent(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsRolledBack("Test rollback");
        
        return !transfer.DomainEvents.Any(e => e is TransferCompletedEvent);
    }

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any pending transfer (not yet completed), NO TransferCompletedEvent SHALL be published.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool PendingTransfer_ShouldNotHave_TransferCompletedEvent(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // The transfer is in Pending status, should not have TransferCompletedEvent
        return !transfer.DomainEvents.Any(e => e is TransferCompletedEvent);
    }

    #endregion

    #region Property 12: Event Publishing - Exactly One Event

    /// <summary>
    /// Feature: transfer-api, Property 12: Event Publishing with Correct Data
    /// **Validates: Requirements 6.2, 10.1, 10.2**
    /// 
    /// For any successfully completed transfer, exactly ONE TransferCompletedEvent SHALL be published.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool CompletedTransfer_ShouldPublish_ExactlyOneTransferCompletedEvent(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.ClearDomainEvents();
        transfer.MarkAsCompleted();
        
        var completedEventCount = transfer.DomainEvents.Count(e => e is TransferCompletedEvent);
        
        return completedEventCount == 1;
    }

    #endregion
}
