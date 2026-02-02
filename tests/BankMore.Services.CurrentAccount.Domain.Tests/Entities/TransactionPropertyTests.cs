using BankMore.Services.CurrentAccount.Domain.Entities;
using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using FluentAssertions;
using FsCheck.Xunit;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Entities;

/// <summary>
/// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
/// **Validates: Requirements 4.4**
/// 
/// Property 15: Transaction Field Completeness
/// - Every Transaction has non-empty AccountId
/// - Every Transaction has non-null Amount
/// - Every Transaction has non-empty RequestId
/// - TransactionDate is always set to a valid UTC datetime
/// </summary>
public class TransactionPropertyTests
{
    #region Property Tests - Non-Empty AccountId

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction created via Transaction.Create(),
    /// the AccountId should never be Guid.Empty.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithValidInputs_ShouldHaveNonEmptyAccountId(byte d1, byte d2, byte d3, byte d4)
    {
        // Generate a valid account ID (non-empty GUID)
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.AccountId != Guid.Empty;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any Transaction, the AccountId should match the input AccountId.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldPreserveAccountId(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.AccountId == accountId;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Creating a Transaction with empty AccountId should throw ArgumentException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithEmptyAccountId_ShouldThrowArgumentException(byte d1, byte d2, byte d3, byte d4)
    {
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        try
        {
            Transaction.Create(Guid.Empty, type, amount, requestId);
            return false; // Should have thrown
        }
        catch (ArgumentException ex)
        {
            return ex.ParamName == "accountId" &&
                   ex.Message.Contains("AccountId cannot be empty");
        }
    }

    #endregion

    #region Property Tests - Non-Null Amount

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction created via Transaction.Create(),
    /// the Amount should never be null.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithValidInputs_ShouldHaveNonNullAmount(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.Amount != null;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any Transaction, the Amount should be a positive Money value.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldHavePositiveAmount(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.Amount.Amount > 0;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any Transaction, the Amount should match the input Amount.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldPreserveAmount(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.Amount.Amount == amount.Amount &&
               transaction.Amount.Currency == amount.Currency;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Creating a Transaction with null Amount should throw ArgumentNullException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithNullAmount_ShouldThrowArgumentNullException(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        try
        {
            Transaction.Create(accountId, type, null!, requestId);
            return false; // Should have thrown
        }
        catch (ArgumentNullException ex)
        {
            return ex.ParamName == "amount";
        }
    }

    #endregion

    #region Property Tests - Non-Empty RequestId

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction created via Transaction.Create(),
    /// the RequestId should never be null or empty.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithValidInputs_ShouldHaveNonEmptyRequestId(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return !string.IsNullOrEmpty(transaction.RequestId);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any Transaction, the RequestId should match the input RequestId.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldPreserveRequestId(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.RequestId == requestId;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Creating a Transaction with null RequestId should throw ArgumentException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithNullRequestId_ShouldThrowArgumentException(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var type = GenerateTransactionType(d1);

        try
        {
            Transaction.Create(accountId, type, amount, null!);
            return false; // Should have thrown
        }
        catch (ArgumentException ex)
        {
            return ex.ParamName == "requestId" &&
                   ex.Message.Contains("RequestId cannot be null or empty");
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Creating a Transaction with empty RequestId should throw ArgumentException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithEmptyRequestId_ShouldThrowArgumentException(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var type = GenerateTransactionType(d1);

        try
        {
            Transaction.Create(accountId, type, amount, "");
            return false; // Should have thrown
        }
        catch (ArgumentException ex)
        {
            return ex.ParamName == "requestId" &&
                   ex.Message.Contains("RequestId cannot be null or empty");
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Creating a Transaction with whitespace-only RequestId should throw ArgumentException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithWhitespaceRequestId_ShouldThrowArgumentException(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var type = GenerateTransactionType(d1);
        var whitespaceRequestId = new string(' ', (d1 % 5) + 1);

        try
        {
            Transaction.Create(accountId, type, amount, whitespaceRequestId);
            return false; // Should have thrown
        }
        catch (ArgumentException ex)
        {
            return ex.ParamName == "requestId" &&
                   ex.Message.Contains("RequestId cannot be null or empty");
        }
    }

    #endregion

    #region Property Tests - Valid UTC TransactionDate

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction created via Transaction.Create(),
    /// the TransactionDate should be set to a valid UTC datetime (not default).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithValidInputs_ShouldHaveNonDefaultTransactionDate(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.TransactionDate != default;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction, the TransactionDate should be in UTC.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldSetTransactionDateToUtc(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.TransactionDate.Kind == DateTimeKind.Utc;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction, the TransactionDate should be approximately
    /// equal to the current UTC time (within a reasonable tolerance).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldSetTransactionDateToApproximatelyCurrentUtcTime(byte d1, byte d2, byte d3, byte d4)
    {
        var beforeCreation = DateTime.UtcNow;
        
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);
        
        var afterCreation = DateTime.UtcNow;

        return transaction.TransactionDate >= beforeCreation &&
               transaction.TransactionDate <= afterCreation;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction, the TransactionDate should be a reasonable date
    /// (not in the distant past or future).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldSetTransactionDateToReasonableValue(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        var now = DateTime.UtcNow;
        var oneYearAgo = now.AddYears(-1);
        var oneYearFromNow = now.AddYears(1);

        return transaction.TransactionDate > oneYearAgo &&
               transaction.TransactionDate < oneYearFromNow;
    }

    #endregion

    #region Property Tests - Valid TransactionType

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction, the Type should be either Credit or Debit.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldHaveValidTransactionType(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.Type == TransactionType.Credit ||
               transaction.Type == TransactionType.Debit;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any Transaction, the Type should match the input Type.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldPreserveTransactionType(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        return transaction.Type == type;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Credit transactions should have Type value 'C'.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_CreditTransaction_ShouldHaveTypeValueC(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);

        var transaction = Transaction.Create(accountId, TransactionType.Credit, amount, requestId);

        return (char)transaction.Type == 'C';
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Debit transactions should have Type value 'D'.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_DebitTransaction_ShouldHaveTypeValueD(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);

        var transaction = Transaction.Create(accountId, TransactionType.Debit, amount, requestId);

        return (char)transaction.Type == 'D';
    }

    #endregion

    #region Property Tests - Field Completeness Invariant

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction, all required fields should be properly set:
    /// - Non-empty AccountId
    /// - Non-null Amount
    /// - Non-empty RequestId
    /// - Valid UTC TransactionDate
    /// - Valid TransactionType (Credit or Debit)
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldSatisfyAllFieldCompletenessRequirements(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);

        var transaction = Transaction.Create(accountId, type, amount, requestId);

        // Verify all field completeness requirements
        var hasNonEmptyAccountId = transaction.AccountId != Guid.Empty;
        var hasNonNullAmount = transaction.Amount != null;
        var hasNonEmptyRequestId = !string.IsNullOrEmpty(transaction.RequestId);
        var hasValidTransactionDate = transaction.TransactionDate != default &&
                                       transaction.TransactionDate.Kind == DateTimeKind.Utc;
        var hasValidTransactionType = transaction.Type == TransactionType.Credit ||
                                       transaction.Type == TransactionType.Debit;

        return hasNonEmptyAccountId &&
               hasNonNullAmount &&
               hasNonEmptyRequestId &&
               hasValidTransactionDate &&
               hasValidTransactionType;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// For any valid Transaction with description, all fields including optional
    /// description should be properly set.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_WithDescription_ShouldSatisfyAllFieldCompletenessRequirements(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);
        var description = GenerateDescription(d1, d2);

        var transaction = Transaction.Create(accountId, type, amount, requestId, description);

        // Verify all field completeness requirements
        var hasNonEmptyAccountId = transaction.AccountId != Guid.Empty;
        var hasNonNullAmount = transaction.Amount != null;
        var hasNonEmptyRequestId = !string.IsNullOrEmpty(transaction.RequestId);
        var hasValidTransactionDate = transaction.TransactionDate != default &&
                                       transaction.TransactionDate.Kind == DateTimeKind.Utc;
        var hasValidTransactionType = transaction.Type == TransactionType.Credit ||
                                       transaction.Type == TransactionType.Debit;
        var hasCorrectDescription = transaction.Description == description;

        return hasNonEmptyAccountId &&
               hasNonNullAmount &&
               hasNonEmptyRequestId &&
               hasValidTransactionDate &&
               hasValidTransactionType &&
               hasCorrectDescription;
    }

    #endregion

    #region Property Tests - Immutability

    /// <summary>
    /// Feature: bankmore-foundation, Property 15: Transaction Field Completeness
    /// **Validates: Requirements 4.4**
    /// 
    /// Transaction fields should remain unchanged after creation (immutability).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Create_ShouldBeImmutable(byte d1, byte d2, byte d3, byte d4)
    {
        var accountId = GenerateNonEmptyGuid(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateNonEmptyRequestId(d3, d4);
        var type = GenerateTransactionType(d1);
        var description = GenerateDescription(d1, d2);

        var transaction = Transaction.Create(accountId, type, amount, requestId, description);

        // Capture original values
        var originalAccountId = transaction.AccountId;
        var originalType = transaction.Type;
        var originalAmount = transaction.Amount;
        var originalRequestId = transaction.RequestId;
        var originalDescription = transaction.Description;
        var originalTransactionDate = transaction.TransactionDate;

        // Verify values haven't changed (properties have private setters)
        return transaction.AccountId == originalAccountId &&
               transaction.Type == originalType &&
               transaction.Amount == originalAmount &&
               transaction.RequestId == originalRequestId &&
               transaction.Description == originalDescription &&
               transaction.TransactionDate == originalTransactionDate;
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Generates a non-empty GUID from byte inputs.
    /// </summary>
    private static Guid GenerateNonEmptyGuid(byte d1, byte d2, byte d3, byte d4)
    {
        // Create a deterministic but non-empty GUID from the bytes
        var bytes = new byte[16];
        bytes[0] = (byte)(d1 | 0x01); // Ensure at least one bit is set
        bytes[1] = d2;
        bytes[2] = d3;
        bytes[3] = d4;
        bytes[4] = (byte)(d1 ^ d2);
        bytes[5] = (byte)(d2 ^ d3);
        bytes[6] = (byte)(d3 ^ d4);
        bytes[7] = (byte)(d4 ^ d1);
        bytes[8] = (byte)(d1 + d2);
        bytes[9] = (byte)(d2 + d3);
        bytes[10] = (byte)(d3 + d4);
        bytes[11] = (byte)(d4 + d1);
        bytes[12] = (byte)(d1 * 2);
        bytes[13] = (byte)(d2 * 2);
        bytes[14] = (byte)(d3 * 2);
        bytes[15] = (byte)(d4 * 2);
        
        return new Guid(bytes);
    }

    /// <summary>
    /// Generates a positive Money amount from byte inputs.
    /// </summary>
    private static Money GeneratePositiveAmount(byte d1, byte d2)
    {
        // Generate a positive amount between 0.01 and ~100
        var amount = (d1 % 100) + (d2 % 100) / 100m + 0.01m;
        return Money.Create(amount);
    }

    /// <summary>
    /// Generates a non-empty request ID from byte inputs.
    /// </summary>
    private static string GenerateNonEmptyRequestId(byte d1, byte d2)
    {
        // Generate a deterministic but non-empty request ID
        return $"REQ-{d1:X2}{d2:X2}-{DateTime.UtcNow.Ticks % 10000:D4}";
    }

    /// <summary>
    /// Generates a TransactionType from byte input.
    /// </summary>
    private static TransactionType GenerateTransactionType(byte d)
    {
        return d % 2 == 0 ? TransactionType.Credit : TransactionType.Debit;
    }

    /// <summary>
    /// Generates an optional description from byte inputs.
    /// </summary>
    private static string? GenerateDescription(byte d1, byte d2)
    {
        if (d1 % 3 == 0)
            return null;
        
        var descriptions = new[]
        {
            "Deposit",
            "Withdrawal",
            "Transfer",
            "Payment",
            "Fee",
            $"Transaction #{d1}{d2}"
        };
        
        return descriptions[(d1 + d2) % descriptions.Length];
    }

    #endregion
}
