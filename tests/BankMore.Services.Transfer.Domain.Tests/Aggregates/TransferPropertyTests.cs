using BankMore.Services.Transfer.Domain.Enums;
using BankMore.Services.Transfer.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using FsCheck.Xunit;
using TransferAggregate = BankMore.Services.Transfer.Domain.Aggregates.Transfer;

namespace BankMore.Services.Transfer.Domain.Tests.Aggregates;

/// <summary>
/// Feature: transfer-api, Property Tests for Transfer Aggregate
/// 
/// Property 11: Transfer Status Transitions
/// - When both debit and credit succeed, status SHALL be "Completed"
/// - When validation fails, status SHALL be "Failed"
/// - When credit fails after debit, status SHALL be "RolledBack"
/// 
/// **Validates: Requirements 5.4, 5.5**
/// </summary>
public class TransferPropertyTests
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

    #region Property 11: Transfer Status Transitions - Completed Status

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4**
    /// 
    /// For any transfer in Pending status, when MarkAsCompleted is called,
    /// the status SHALL be "Completed".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_WhenMarkedAsCompleted_StatusShouldBeCompleted(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // Verify initial status is Pending
        if (transfer.Status != TransferStatus.Pending)
            return false;
        
        // Mark as completed (simulating both debit and credit succeeded)
        transfer.MarkAsCompleted();
        
        return transfer.Status == TransferStatus.Completed;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4**
    /// 
    /// For any transfer, when both debit and credit succeed (MarkAsCompleted called),
    /// the status SHALL be exactly "Completed" regardless of transfer parameters.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_CompletedStatus_ShouldBeExactlyCompleted(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.MarkAsCompleted();
        
        // Verify the status is exactly Completed (not any other value)
        return transfer.Status == TransferStatus.Completed &&
               transfer.Status != TransferStatus.Pending &&
               transfer.Status != TransferStatus.Failed &&
               transfer.Status != TransferStatus.RolledBack;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4**
    /// 
    /// For any transfer marked as completed, the status should remain Completed
    /// and not change to any other status.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_CompletedStatus_ShouldBeFinal(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.MarkAsCompleted();
        
        // Attempting to change status should throw
        bool cannotMarkAsFailed = false;
        bool cannotMarkAsRolledBack = false;
        bool cannotMarkAsCompletedAgain = false;
        
        try
        {
            transfer.MarkAsFailed();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsFailed = true;
        }
        
        try
        {
            transfer.MarkAsRolledBack();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsRolledBack = true;
        }
        
        try
        {
            transfer.MarkAsCompleted();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsCompletedAgain = true;
        }
        
        return cannotMarkAsFailed && cannotMarkAsRolledBack && cannotMarkAsCompletedAgain;
    }

    #endregion

    #region Property 11: Transfer Status Transitions - Failed Status

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.5**
    /// 
    /// For any transfer in Pending status, when validation fails (MarkAsFailed called),
    /// the status SHALL be "Failed".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_WhenValidationFails_StatusShouldBeFailed(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // Verify initial status is Pending
        if (transfer.Status != TransferStatus.Pending)
            return false;
        
        // Mark as failed (simulating validation failure)
        transfer.MarkAsFailed("Validation failed");
        
        return transfer.Status == TransferStatus.Failed;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.5**
    /// 
    /// For any transfer, when validation fails (MarkAsFailed called),
    /// the status SHALL be exactly "Failed" regardless of transfer parameters.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_FailedStatus_ShouldBeExactlyFailed(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.MarkAsFailed();
        
        // Verify the status is exactly Failed (not any other value)
        return transfer.Status == TransferStatus.Failed &&
               transfer.Status != TransferStatus.Pending &&
               transfer.Status != TransferStatus.Completed &&
               transfer.Status != TransferStatus.RolledBack;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.5**
    /// 
    /// For any transfer marked as failed, the status should remain Failed
    /// and not change to any other status.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_FailedStatus_ShouldBeFinal(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.MarkAsFailed();
        
        // Attempting to change status should throw
        bool cannotMarkAsCompleted = false;
        bool cannotMarkAsRolledBack = false;
        bool cannotMarkAsFailedAgain = false;
        
        try
        {
            transfer.MarkAsCompleted();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsCompleted = true;
        }
        
        try
        {
            transfer.MarkAsRolledBack();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsRolledBack = true;
        }
        
        try
        {
            transfer.MarkAsFailed();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsFailedAgain = true;
        }
        
        return cannotMarkAsCompleted && cannotMarkAsRolledBack && cannotMarkAsFailedAgain;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.5**
    /// 
    /// For any transfer, MarkAsFailed should work with or without a reason parameter.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_MarkAsFailed_ShouldWorkWithOrWithoutReason(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer1 = CreateValidPendingTransfer(d1, d2, d3, d4);
        var transfer2 = CreateValidPendingTransfer((byte)(d1 + 1), (byte)(d2 + 1), (byte)(d3 + 1), (byte)(d4 + 1));
        
        // Mark first transfer as failed without reason
        transfer1.MarkAsFailed();
        
        // Mark second transfer as failed with reason
        transfer2.MarkAsFailed("Insufficient funds");
        
        return transfer1.Status == TransferStatus.Failed && 
               transfer2.Status == TransferStatus.Failed;
    }

    #endregion

    #region Property 11: Transfer Status Transitions - RolledBack Status

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any transfer in Pending status, when credit fails after debit (MarkAsRolledBack called),
    /// the status SHALL be "RolledBack".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_WhenCreditFailsAfterDebit_StatusShouldBeRolledBack(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // Verify initial status is Pending
        if (transfer.Status != TransferStatus.Pending)
            return false;
        
        // Mark as rolled back (simulating credit failure after debit)
        transfer.MarkAsRolledBack("Credit failed after debit");
        
        return transfer.Status == TransferStatus.RolledBack;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any transfer, when credit fails after debit (MarkAsRolledBack called),
    /// the status SHALL be exactly "RolledBack" regardless of transfer parameters.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_RolledBackStatus_ShouldBeExactlyRolledBack(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.MarkAsRolledBack();
        
        // Verify the status is exactly RolledBack (not any other value)
        return transfer.Status == TransferStatus.RolledBack &&
               transfer.Status != TransferStatus.Pending &&
               transfer.Status != TransferStatus.Completed &&
               transfer.Status != TransferStatus.Failed;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any transfer marked as rolled back, the status should remain RolledBack
    /// and not change to any other status.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_RolledBackStatus_ShouldBeFinal(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        transfer.MarkAsRolledBack();
        
        // Attempting to change status should throw
        bool cannotMarkAsCompleted = false;
        bool cannotMarkAsFailed = false;
        bool cannotMarkAsRolledBackAgain = false;
        
        try
        {
            transfer.MarkAsCompleted();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsCompleted = true;
        }
        
        try
        {
            transfer.MarkAsFailed();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsFailed = true;
        }
        
        try
        {
            transfer.MarkAsRolledBack();
        }
        catch (DomainException ex) when (ex.ErrorType == "INVALID_STATUS_TRANSITION")
        {
            cannotMarkAsRolledBackAgain = true;
        }
        
        return cannotMarkAsCompleted && cannotMarkAsFailed && cannotMarkAsRolledBackAgain;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any transfer, MarkAsRolledBack should work with or without a reason parameter.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_MarkAsRolledBack_ShouldWorkWithOrWithoutReason(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer1 = CreateValidPendingTransfer(d1, d2, d3, d4);
        var transfer2 = CreateValidPendingTransfer((byte)(d1 + 1), (byte)(d2 + 1), (byte)(d3 + 1), (byte)(d4 + 1));
        
        // Mark first transfer as rolled back without reason
        transfer1.MarkAsRolledBack();
        
        // Mark second transfer as rolled back with reason
        transfer2.MarkAsRolledBack("Destination account credit failed");
        
        return transfer1.Status == TransferStatus.RolledBack && 
               transfer2.Status == TransferStatus.RolledBack;
    }

    #endregion

    #region Property 11: Transfer Status Transitions - Initial Status

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any newly created transfer, the initial status SHALL be "Pending".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_NewlyCreated_StatusShouldBePending(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        return transfer.Status == TransferStatus.Pending;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any transfer, status transitions are only allowed from Pending status.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_StatusTransitions_OnlyAllowedFromPending(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // Initial status should be Pending
        if (transfer.Status != TransferStatus.Pending)
            return false;
        
        // All transitions should be allowed from Pending
        // We'll test one transition and verify it works
        var transitionType = d1 % 3;
        
        switch (transitionType)
        {
            case 0:
                transfer.MarkAsCompleted();
                return transfer.Status == TransferStatus.Completed;
            case 1:
                transfer.MarkAsFailed();
                return transfer.Status == TransferStatus.Failed;
            case 2:
                transfer.MarkAsRolledBack();
                return transfer.Status == TransferStatus.RolledBack;
            default:
                return false;
        }
    }

    #endregion

    #region Property 11: Transfer Status Transitions - Mutual Exclusivity

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any transfer, the status can only be one of: Pending, Completed, Failed, or RolledBack.
    /// These statuses are mutually exclusive.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_Status_ShouldBeMutuallyExclusive(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // Apply a random transition
        var transitionType = d1 % 3;
        switch (transitionType)
        {
            case 0:
                transfer.MarkAsCompleted();
                break;
            case 1:
                transfer.MarkAsFailed();
                break;
            case 2:
                transfer.MarkAsRolledBack();
                break;
        }
        
        // Count how many status conditions are true (should be exactly 1)
        var statusCount = 0;
        if (transfer.Status == TransferStatus.Pending) statusCount++;
        if (transfer.Status == TransferStatus.Completed) statusCount++;
        if (transfer.Status == TransferStatus.Failed) statusCount++;
        if (transfer.Status == TransferStatus.RolledBack) statusCount++;
        
        return statusCount == 1;
    }

    /// <summary>
    /// Feature: transfer-api, Property 11: Transfer Status Transitions
    /// **Validates: Requirements 5.4, 5.5**
    /// 
    /// For any transfer, after a status transition, the transfer data (amount, accounts, etc.)
    /// should remain unchanged.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Transfer_StatusTransition_ShouldNotChangeTransferData(byte d1, byte d2, byte d3, byte d4)
    {
        var transfer = CreateValidPendingTransfer(d1, d2, d3, d4);
        
        // Capture original values
        var originalTransferId = transfer.TransferId;
        var originalSourceAccountId = transfer.SourceAccountId;
        var originalSourceAccountNumber = transfer.SourceAccountNumber;
        var originalDestinationAccountNumber = transfer.DestinationAccountNumber;
        var originalAmount = transfer.Amount.Amount;
        var originalFee = transfer.Fee.Amount;
        var originalTotalAmount = transfer.TotalAmount.Amount;
        var originalRequestId = transfer.RequestId;
        
        // Apply a transition
        transfer.MarkAsCompleted();
        
        // Verify all data remains unchanged
        return transfer.TransferId == originalTransferId &&
               transfer.SourceAccountId == originalSourceAccountId &&
               transfer.SourceAccountNumber == originalSourceAccountNumber &&
               transfer.DestinationAccountNumber == originalDestinationAccountNumber &&
               transfer.Amount.Amount == originalAmount &&
               transfer.Fee.Amount == originalFee &&
               transfer.TotalAmount.Amount == originalTotalAmount &&
               transfer.RequestId == originalRequestId;
    }

    #endregion
}
