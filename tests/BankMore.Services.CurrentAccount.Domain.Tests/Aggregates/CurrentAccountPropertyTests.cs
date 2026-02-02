using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using FsCheck.Xunit;
using CurrentAccountAggregate = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.Domain.Tests.Aggregates;

/// <summary>
/// Feature: bankmore-foundation, Property Tests for CurrentAccount Aggregate
/// 
/// Property 11: New Account Defaults
/// - New accounts are active (IsActive = true)
/// - New accounts have zero balance
/// - New accounts have a valid account number (format XXXX-XXXXX)
/// - New accounts have CreatedAt close to current time
/// 
/// Property 12: Inactive Account Operation Blocking
/// - Inactive accounts cannot perform credit transactions
/// - Inactive accounts cannot perform debit transactions
/// - Both operations throw DomainException with ACCOUNT_INACTIVE error type
/// 
/// Property 14: Balance Calculation Formula
/// - Balance = sum(credits) - sum(debits)
/// - Balance is always >= 0 (enforced by debit validation)
/// - Adding a credit increases balance by exactly that amount
/// - Adding a debit decreases balance by exactly that amount
/// 
/// **Validates: Requirements 3.4, 3.5, 4.1, 4.2, 4.6**
/// </summary>
public class CurrentAccountPropertyTests
{
    #region Helper Methods

    /// <summary>
    /// Generates a valid Document from byte inputs.
    /// Uses a known valid CPF for simplicity.
    /// </summary>
    private static Document GenerateValidDocument(byte d1)
    {
        // Use a set of known valid CPFs
        var validCpfs = new[]
        {
            "12345678909",
            "98765432100",
            "11144477735",
            "52998224725",
            "71428793860"
        };
        return Document.Create(validCpfs[d1 % validCpfs.Length]);
    }

    /// <summary>
    /// Generates a valid name from byte inputs.
    /// </summary>
    private static string GenerateValidName(byte d1, byte d2)
    {
        var names = new[]
        {
            "John Doe",
            "Jane Smith",
            "Carlos Silva",
            "Maria Santos",
            "Pedro Oliveira",
            "Ana Costa"
        };
        return names[(d1 + d2) % names.Length];
    }

    /// <summary>
    /// Generates a valid password hash from byte inputs.
    /// </summary>
    private static string GenerateValidPasswordHash(byte d1, byte d2)
    {
        return $"hashed_password_{d1:X2}{d2:X2}";
    }

    /// <summary>
    /// Creates a valid CurrentAccount from byte inputs.
    /// </summary>
    private static CurrentAccountAggregate CreateValidAccount(byte d1, byte d2, byte d3, byte d4)
    {
        var name = GenerateValidName(d1, d2);
        var document = GenerateValidDocument(d3);
        var passwordHash = GenerateValidPasswordHash(d3, d4);
        return CurrentAccountAggregate.Create(name, document, passwordHash);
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
    private static string GenerateRequestId(byte d1, byte d2)
    {
        return $"REQ-{d1:X2}{d2:X2}-{DateTime.UtcNow.Ticks % 10000:D4}";
    }

    #endregion

    #region Property 11: New Account Defaults - IsActive

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount instance, the IsActive property should be true.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_ShouldBeActive(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.IsActive == true;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, IsActive should always be true regardless of input parameters.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_IsActiveAlwaysTrue_RegardlessOfInputs(byte d1, byte d2, byte d3, byte d4)
    {
        var name = GenerateValidName(d1, d2);
        var document = GenerateValidDocument(d3);
        var passwordHash = GenerateValidPasswordHash(d3, d4);
        
        var account = CurrentAccountAggregate.Create(name, document, passwordHash);
        
        return account.IsActive;
    }

    #endregion

    #region Property 11: New Account Defaults - Zero Balance

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount instance, the balance should be zero.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_ShouldHaveZeroBalance(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.CalculateBalance().Amount == 0;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, the transactions collection should be empty.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_ShouldHaveEmptyTransactions(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.Transactions.Count == 0;
    }

    #endregion

    #region Property 11: New Account Defaults - Valid Account Number

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, the AccountNumber should not be null.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_ShouldHaveNonNullAccountNumber(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.AccountNumber != null;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, the AccountNumber should match format XXXX-XXXXX.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_AccountNumberShouldMatchFormat(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        var pattern = @"^\d{4}-\d{5}$";
        return System.Text.RegularExpressions.Regex.IsMatch(account.AccountNumber.Value, pattern);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, the AccountNumber should have exactly 10 characters (4 digits + hyphen + 5 digits).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_AccountNumberShouldHaveCorrectLength(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.AccountNumber.Value.Length == 10;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, the AccountNumber should contain a hyphen at position 4.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_AccountNumberShouldHaveHyphenAtCorrectPosition(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.AccountNumber.Value[4] == '-';
    }

    #endregion

    #region Property 11: New Account Defaults - CreatedAt Close to Current Time

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, CreatedAt should be set to approximately the current UTC time.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_CreatedAtShouldBeCloseToCurrentTime(byte d1, byte d2, byte d3, byte d4)
    {
        var beforeCreation = DateTime.UtcNow;
        var account = CreateValidAccount(d1, d2, d3, d4);
        var afterCreation = DateTime.UtcNow;
        
        return account.CreatedAt >= beforeCreation && account.CreatedAt <= afterCreation;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, CreatedAt should be in UTC.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_CreatedAtShouldBeUtc(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.CreatedAt.Kind == DateTimeKind.Utc;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, CreatedAt should not be default DateTime.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_CreatedAtShouldNotBeDefault(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.CreatedAt != default;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, UpdatedAt should be null.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_UpdatedAtShouldBeNull(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.UpdatedAt == null;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, DeletedAt should be null.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_DeletedAtShouldBeNull(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.DeletedAt == null;
    }

    #endregion

    #region Property 11: New Account Defaults - All Defaults Combined

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, all default properties should be correctly set:
    /// - IsActive = true
    /// - Balance = 0
    /// - Valid AccountNumber (format XXXX-XXXXX)
    /// - CreatedAt close to current UTC time
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_ShouldSatisfyAllDefaultRequirements(byte d1, byte d2, byte d3, byte d4)
    {
        var beforeCreation = DateTime.UtcNow;
        var account = CreateValidAccount(d1, d2, d3, d4);
        var afterCreation = DateTime.UtcNow;
        
        var isActive = account.IsActive == true;
        var hasZeroBalance = account.CalculateBalance().Amount == 0;
        var hasValidAccountNumber = System.Text.RegularExpressions.Regex.IsMatch(
            account.AccountNumber.Value, @"^\d{4}-\d{5}$");
        var hasValidCreatedAt = account.CreatedAt >= beforeCreation && 
                                 account.CreatedAt <= afterCreation &&
                                 account.CreatedAt.Kind == DateTimeKind.Utc;
        
        return isActive && hasZeroBalance && hasValidAccountNumber && hasValidCreatedAt;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 11: New Account Defaults
    /// **Validates: Requirements 3.4**
    /// 
    /// For any newly created CurrentAccount, AccountId should be a non-empty GUID.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool NewAccount_ShouldHaveNonEmptyAccountId(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        return account.AccountId != Guid.Empty;
    }

    #endregion

    #region Property 12: Inactive Account Operation Blocking - Credit Transactions

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// For any CurrentAccount with IsActive = false, calling AddTransaction with Credit type
    /// should throw a DomainException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InactiveAccount_CreditShouldThrowDomainException(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        account.Deactivate();
        
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateRequestId(d3, d4);
        
        try
        {
            account.AddTransaction(TransactionType.Credit, amount, requestId);
            return false; // Should have thrown
        }
        catch (DomainException)
        {
            return true;
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// For any inactive account, credit transaction should throw DomainException with ACCOUNT_INACTIVE error type.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InactiveAccount_CreditShouldThrowWithAccountInactiveErrorType(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        account.Deactivate();
        
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateRequestId(d3, d4);
        
        try
        {
            account.AddTransaction(TransactionType.Credit, amount, requestId);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "ACCOUNT_INACTIVE";
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// For any inactive account, credit transaction should throw regardless of the amount.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InactiveAccount_CreditShouldThrowRegardlessOfAmount(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        account.Deactivate();
        
        // Generate various amounts
        var amounts = new[]
        {
            Money.Create(0.01m),
            Money.Create(1.00m),
            Money.Create(100.00m),
            Money.Create(1000.00m)
        };
        var amount = amounts[d1 % amounts.Length];
        var requestId = GenerateRequestId(d3, d4);
        
        try
        {
            account.AddTransaction(TransactionType.Credit, amount, requestId);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "ACCOUNT_INACTIVE";
        }
    }

    #endregion

    #region Property 12: Inactive Account Operation Blocking - Debit Transactions

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// For any CurrentAccount with IsActive = false, calling AddTransaction with Debit type
    /// should throw a DomainException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InactiveAccount_DebitShouldThrowDomainException(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        // Add some credit first so we have balance
        account.AddTransaction(TransactionType.Credit, Money.Create(1000.00m), GenerateRequestId(d1, d2));
        account.Deactivate();
        
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateRequestId(d3, d4);
        
        try
        {
            account.AddTransaction(TransactionType.Debit, amount, requestId);
            return false; // Should have thrown
        }
        catch (DomainException)
        {
            return true;
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// For any inactive account, debit transaction should throw DomainException with ACCOUNT_INACTIVE error type.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InactiveAccount_DebitShouldThrowWithAccountInactiveErrorType(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        // Add some credit first so we have balance
        account.AddTransaction(TransactionType.Credit, Money.Create(1000.00m), GenerateRequestId(d1, d2));
        account.Deactivate();
        
        var amount = GeneratePositiveAmount(d1, d2);
        var requestId = GenerateRequestId(d3, d4);
        
        try
        {
            account.AddTransaction(TransactionType.Debit, amount, requestId);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "ACCOUNT_INACTIVE";
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// For any inactive account with sufficient balance, debit should still throw ACCOUNT_INACTIVE.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InactiveAccount_DebitShouldThrowEvenWithSufficientBalance(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        // Add large credit to ensure sufficient balance
        account.AddTransaction(TransactionType.Credit, Money.Create(10000.00m), GenerateRequestId(d1, d2));
        account.Deactivate();
        
        // Try to debit a small amount
        var amount = Money.Create(1.00m);
        var requestId = GenerateRequestId(d3, d4);
        
        try
        {
            account.AddTransaction(TransactionType.Debit, amount, requestId);
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "ACCOUNT_INACTIVE";
        }
    }

    #endregion

    #region Property 12: Inactive Account Operation Blocking - Both Operations

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// For any inactive account, both credit and debit operations should throw DomainException.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool InactiveAccount_BothOperationsShouldThrow(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        // Add credit before deactivating
        account.AddTransaction(TransactionType.Credit, Money.Create(1000.00m), GenerateRequestId(d1, d2));
        account.Deactivate();
        
        var amount = GeneratePositiveAmount(d1, d2);
        
        bool creditThrew = false;
        bool debitThrew = false;
        
        try
        {
            account.AddTransaction(TransactionType.Credit, amount, GenerateRequestId(d3, d4));
        }
        catch (DomainException ex) when (ex.ErrorType == "ACCOUNT_INACTIVE")
        {
            creditThrew = true;
        }
        
        try
        {
            account.AddTransaction(TransactionType.Debit, amount, GenerateRequestId(d1, d3));
        }
        catch (DomainException ex) when (ex.ErrorType == "ACCOUNT_INACTIVE")
        {
            debitThrew = true;
        }
        
        return creditThrew && debitThrew;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 12: Inactive Account Operation Blocking
    /// **Validates: Requirements 3.5**
    /// 
    /// Active accounts should allow transactions, but inactive accounts should not.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool ActiveAccount_ShouldAllowTransactions_InactiveAccountShouldNot(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        var amount = GeneratePositiveAmount(d1, d2);
        
        // Active account should allow credit
        bool activeAllowsCredit = true;
        try
        {
            account.AddTransaction(TransactionType.Credit, amount, GenerateRequestId(d1, d2));
        }
        catch
        {
            activeAllowsCredit = false;
        }
        
        // Deactivate
        account.Deactivate();
        
        // Inactive account should not allow credit
        bool inactiveBlocksCredit = false;
        try
        {
            account.AddTransaction(TransactionType.Credit, amount, GenerateRequestId(d3, d4));
        }
        catch (DomainException ex) when (ex.ErrorType == "ACCOUNT_INACTIVE")
        {
            inactiveBlocksCredit = true;
        }
        
        return activeAllowsCredit && inactiveBlocksCredit;
    }

    #endregion

    #region Property 14: Balance Calculation Formula - Basic Formula

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.1, 4.2, 4.6**
    /// 
    /// For any CurrentAccount with transactions, Balance = sum(credits) - sum(debits).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_ShouldEqualSumOfCreditsMinusSumOfDebits(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Generate credit amounts (ensure minimum of 50 each)
        var creditAmount1 = (d1 % 50) + 50.00m;
        var creditAmount2 = (d2 % 50) + 50.00m;
        
        // Generate debit amount (ensure it's less than total credits - max 60)
        var totalCredits = creditAmount1 + creditAmount2;
        var debitAmount = (d3 % 30) + 1.00m; // Max 31, always less than min total credits of 100
        
        // Add transactions
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount1), GenerateRequestId(d1, d2));
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount2), GenerateRequestId(d2, d3));
        account.AddTransaction(TransactionType.Debit, Money.Create(debitAmount), GenerateRequestId(d3, d4));
        
        var balance = account.CalculateBalance();
        var expectedBalance = totalCredits - debitAmount;
        
        return balance.Amount == expectedBalance;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.6**
    /// 
    /// For any account with only credits, balance should equal sum of all credits.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_WithOnlyCredits_ShouldEqualSumOfCredits(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        var creditAmount1 = (d1 % 100) + 0.01m;
        var creditAmount2 = (d2 % 100) + 0.01m;
        var creditAmount3 = (d3 % 100) + 0.01m;
        
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount1), GenerateRequestId(d1, d2));
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount2), GenerateRequestId(d2, d3));
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount3), GenerateRequestId(d3, d4));
        
        var balance = account.CalculateBalance();
        var expectedBalance = Math.Round(creditAmount1, 2) + Math.Round(creditAmount2, 2) + Math.Round(creditAmount3, 2);
        
        return balance.Amount == expectedBalance;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.6**
    /// 
    /// For any account where credits equal debits, balance should be zero.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_WhenCreditsEqualDebits_ShouldBeZero(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        var amount = (d1 % 100) + (d2 % 100) / 100m + 0.01m;
        
        account.AddTransaction(TransactionType.Credit, Money.Create(amount), GenerateRequestId(d1, d2));
        account.AddTransaction(TransactionType.Debit, Money.Create(amount), GenerateRequestId(d3, d4));
        
        var balance = account.CalculateBalance();
        
        return balance.Amount == 0;
    }

    #endregion

    #region Property 14: Balance Calculation Formula - Balance Always >= 0

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.2, 4.6**
    /// 
    /// Balance is always >= 0 (enforced by debit validation).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_ShouldAlwaysBeNonNegative(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add some credits
        var creditAmount = (d1 % 100) + (d2 % 50) + 10.00m;
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount), GenerateRequestId(d1, d2));
        
        // Try to debit various amounts (only valid ones will succeed)
        var debitAmount = (d3 % 50) + 1.00m;
        if (debitAmount <= creditAmount)
        {
            account.AddTransaction(TransactionType.Debit, Money.Create(debitAmount), GenerateRequestId(d3, d4));
        }
        
        var balance = account.CalculateBalance();
        
        return balance.Amount >= 0;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.2**
    /// 
    /// Attempting to debit more than balance should be rejected (INSUFFICIENT_FUNDS).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_DebitExceedingBalance_ShouldBeRejected(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add a small credit
        var creditAmount = (d1 % 50) + 1.00m;
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount), GenerateRequestId(d1, d2));
        
        // Try to debit more than the balance
        var debitAmount = creditAmount + (d3 % 50) + 1.00m;
        
        try
        {
            account.AddTransaction(TransactionType.Debit, Money.Create(debitAmount), GenerateRequestId(d3, d4));
            return false; // Should have thrown
        }
        catch (DomainException ex)
        {
            return ex.ErrorType == "INSUFFICIENT_FUNDS";
        }
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.2, 4.6**
    /// 
    /// After any sequence of valid transactions, balance should never be negative.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_AfterValidTransactions_ShouldNeverBeNegative(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add multiple credits
        var credit1 = (d1 % 50) + 10.00m;
        var credit2 = (d2 % 50) + 10.00m;
        account.AddTransaction(TransactionType.Credit, Money.Create(credit1), GenerateRequestId(d1, d2));
        account.AddTransaction(TransactionType.Credit, Money.Create(credit2), GenerateRequestId(d2, d3));
        
        // Add valid debits (less than total credits)
        var totalCredits = credit1 + credit2;
        var debit1 = Math.Min((d3 % 30) + 1.00m, totalCredits / 2);
        account.AddTransaction(TransactionType.Debit, Money.Create(debit1), GenerateRequestId(d3, d4));
        
        var balance = account.CalculateBalance();
        
        return balance.Amount >= 0;
    }

    #endregion

    #region Property 14: Balance Calculation Formula - Credit Increases Balance

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.1, 4.6**
    /// 
    /// Adding a credit increases balance by exactly that amount.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_AddingCredit_ShouldIncreaseByExactAmount(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Get initial balance
        var initialBalance = account.CalculateBalance().Amount;
        
        // Add a credit
        var creditAmount = (d1 % 100) + (d2 % 100) / 100m + 0.01m;
        var roundedCreditAmount = Math.Round(creditAmount, 2);
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount), GenerateRequestId(d1, d2));
        
        // Get new balance
        var newBalance = account.CalculateBalance().Amount;
        
        return newBalance == initialBalance + roundedCreditAmount;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.1, 4.6**
    /// 
    /// Adding multiple credits should increase balance by the sum of all credits.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_AddingMultipleCredits_ShouldIncreaseBySum(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        var credit1 = Math.Round((d1 % 50) + 0.01m, 2);
        var credit2 = Math.Round((d2 % 50) + 0.01m, 2);
        var credit3 = Math.Round((d3 % 50) + 0.01m, 2);
        
        account.AddTransaction(TransactionType.Credit, Money.Create(credit1), GenerateRequestId(d1, d2));
        account.AddTransaction(TransactionType.Credit, Money.Create(credit2), GenerateRequestId(d2, d3));
        account.AddTransaction(TransactionType.Credit, Money.Create(credit3), GenerateRequestId(d3, d4));
        
        var balance = account.CalculateBalance().Amount;
        var expectedBalance = credit1 + credit2 + credit3;
        
        return balance == expectedBalance;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.1**
    /// 
    /// Credit transaction should always increase balance (never decrease).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_CreditShouldNeverDecreaseBalance(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add initial credit
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), GenerateRequestId(d1, d2));
        var balanceBefore = account.CalculateBalance().Amount;
        
        // Add another credit
        var creditAmount = (d3 % 100) + 0.01m;
        account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount), GenerateRequestId(d3, d4));
        var balanceAfter = account.CalculateBalance().Amount;
        
        return balanceAfter >= balanceBefore;
    }

    #endregion

    #region Property 14: Balance Calculation Formula - Debit Decreases Balance

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.2, 4.6**
    /// 
    /// Adding a debit decreases balance by exactly that amount.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_AddingDebit_ShouldDecreaseByExactAmount(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add initial credit to have balance
        var initialCredit = 1000.00m;
        account.AddTransaction(TransactionType.Credit, Money.Create(initialCredit), GenerateRequestId(d1, d2));
        var balanceBefore = account.CalculateBalance().Amount;
        
        // Add a debit
        var debitAmount = (d3 % 100) + (d4 % 100) / 100m + 0.01m;
        var roundedDebitAmount = Math.Round(debitAmount, 2);
        account.AddTransaction(TransactionType.Debit, Money.Create(debitAmount), GenerateRequestId(d3, d4));
        
        // Get new balance
        var balanceAfter = account.CalculateBalance().Amount;
        
        return balanceAfter == balanceBefore - roundedDebitAmount;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.2, 4.6**
    /// 
    /// Adding multiple debits should decrease balance by the sum of all debits.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_AddingMultipleDebits_ShouldDecreaseBySum(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add large initial credit
        var initialCredit = 1000.00m;
        account.AddTransaction(TransactionType.Credit, Money.Create(initialCredit), GenerateRequestId(d1, d2));
        
        var debit1 = Math.Round((d1 % 30) + 0.01m, 2);
        var debit2 = Math.Round((d2 % 30) + 0.01m, 2);
        var debit3 = Math.Round((d3 % 30) + 0.01m, 2);
        
        account.AddTransaction(TransactionType.Debit, Money.Create(debit1), GenerateRequestId(d2, d3));
        account.AddTransaction(TransactionType.Debit, Money.Create(debit2), GenerateRequestId(d3, d4));
        account.AddTransaction(TransactionType.Debit, Money.Create(debit3), GenerateRequestId(d4, d1));
        
        var balance = account.CalculateBalance().Amount;
        var expectedBalance = initialCredit - debit1 - debit2 - debit3;
        
        return balance == expectedBalance;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.2**
    /// 
    /// Debit transaction should always decrease balance (never increase).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_DebitShouldNeverIncreaseBalance(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add initial credit
        account.AddTransaction(TransactionType.Credit, Money.Create(1000.00m), GenerateRequestId(d1, d2));
        var balanceBefore = account.CalculateBalance().Amount;
        
        // Add a debit
        var debitAmount = (d3 % 100) + 0.01m;
        account.AddTransaction(TransactionType.Debit, Money.Create(debitAmount), GenerateRequestId(d3, d4));
        var balanceAfter = account.CalculateBalance().Amount;
        
        return balanceAfter <= balanceBefore;
    }

    #endregion

    #region Property 14: Balance Calculation Formula - Complex Scenarios

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.1, 4.2, 4.6**
    /// 
    /// For any sequence of credits and debits, balance should equal sum(credits) - sum(debits).
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_ComplexSequence_ShouldFollowFormula(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Generate a sequence of transactions
        var credit1 = Math.Round((d1 % 100) + 50.00m, 2);
        var credit2 = Math.Round((d2 % 100) + 50.00m, 2);
        var credit3 = Math.Round((d3 % 100) + 50.00m, 2);
        
        var totalCredits = credit1 + credit2 + credit3;
        
        // Debits should be less than total credits
        var debit1 = Math.Round((d1 % 30) + 1.00m, 2);
        var debit2 = Math.Round((d2 % 30) + 1.00m, 2);
        
        // Add transactions in mixed order
        account.AddTransaction(TransactionType.Credit, Money.Create(credit1), GenerateRequestId(d1, d2));
        account.AddTransaction(TransactionType.Debit, Money.Create(debit1), GenerateRequestId(d2, d3));
        account.AddTransaction(TransactionType.Credit, Money.Create(credit2), GenerateRequestId(d3, d4));
        account.AddTransaction(TransactionType.Credit, Money.Create(credit3), GenerateRequestId(d4, d1));
        account.AddTransaction(TransactionType.Debit, Money.Create(debit2), GenerateRequestId(d1, d3));
        
        var balance = account.CalculateBalance().Amount;
        var expectedBalance = totalCredits - debit1 - debit2;
        
        return balance == expectedBalance;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.6**
    /// 
    /// Balance calculation should be idempotent - calling it multiple times should return the same result.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_CalculationShouldBeIdempotent(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add some transactions
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), GenerateRequestId(d1, d2));
        account.AddTransaction(TransactionType.Debit, Money.Create(30.00m), GenerateRequestId(d3, d4));
        
        // Calculate balance multiple times
        var balance1 = account.CalculateBalance().Amount;
        var balance2 = account.CalculateBalance().Amount;
        var balance3 = account.CalculateBalance().Amount;
        
        return balance1 == balance2 && balance2 == balance3;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 14: Balance Calculation Formula
    /// **Validates: Requirements 4.6**
    /// 
    /// Balance calculation should not modify the account state.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool Balance_CalculationShouldNotModifyState(byte d1, byte d2, byte d3, byte d4)
    {
        var account = CreateValidAccount(d1, d2, d3, d4);
        
        // Add some transactions
        account.AddTransaction(TransactionType.Credit, Money.Create(100.00m), GenerateRequestId(d1, d2));
        
        var transactionCountBefore = account.Transactions.Count;
        var isActiveBefore = account.IsActive;
        
        // Calculate balance
        _ = account.CalculateBalance();
        
        var transactionCountAfter = account.Transactions.Count;
        var isActiveAfter = account.IsActive;
        
        return transactionCountBefore == transactionCountAfter && isActiveBefore == isActiveAfter;
    }

    #endregion

    #region Property 24: Data Anonymization

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes right-to-erasure processing (Anonymize),
/// the Name should be replaced with "***ANONYMIZED***".
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_NameShouldBeAnonymized(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    account.Anonymize();
    
    return account.Name == "***ANONYMIZED***";
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes right-to-erasure processing (Anonymize),
/// the Document should be pseudonymized (different from original value).
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_DocumentShouldBePseudonymized(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    var originalDocumentValue = account.Document.Value;
    
    account.Anonymize();
    
    return account.Document.Value != originalDocumentValue;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes right-to-erasure processing (Anonymize),
/// the pseudonymized document should be deterministic (same input produces same output).
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_DocumentPseudonymizationShouldBeDeterministic(byte d1, byte d2, byte d3, byte d4)
{
    var account1 = CreateValidAccount(d1, d2, d3, d4);
    var account2 = CreateValidAccount(d1, d2, d3, d4);
    
    // Both accounts have the same document
    var originalDocument1 = account1.Document.Value;
    var originalDocument2 = account2.Document.Value;
    
    // Verify they start with the same document
    if (originalDocument1 != originalDocument2)
        return true; // Skip if documents are different (shouldn't happen with same inputs)
    
    account1.Anonymize();
    account2.Anonymize();
    
    // Pseudonymized documents should be identical for the same original value
    return account1.Document.Value == account2.Document.Value;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes right-to-erasure processing (Anonymize),
/// transaction records should be preserved (count unchanged).
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_TransactionRecordsShouldBePreserved(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    // Add some transactions before anonymization
    var numTransactions = (d1 % 5) + 1; // 1 to 5 transactions
    for (int i = 0; i < numTransactions; i++)
    {
        var amount = Money.Create((d2 % 100) + 10.00m);
        account.AddTransaction(TransactionType.Credit, amount, GenerateRequestId((byte)(d3 + i), (byte)(d4 + i)));
    }
    
    var transactionCountBefore = account.Transactions.Count;
    
    account.Anonymize();
    
    var transactionCountAfter = account.Transactions.Count;
    
    return transactionCountBefore == transactionCountAfter;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes right-to-erasure processing (Anonymize),
/// the account should be deactivated (IsActive = false).
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_AccountShouldBeDeactivated(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    // Verify account starts as active
    if (!account.IsActive)
        return true; // Skip if already inactive (shouldn't happen)
    
    account.Anonymize();
    
    return account.IsActive == false;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes right-to-erasure processing (Anonymize),
/// the DeletedAt timestamp should be set.
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_DeletedAtShouldBeSet(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    // Verify DeletedAt starts as null
    if (account.DeletedAt != null)
        return true; // Skip if already set (shouldn't happen)
    
    var beforeAnonymize = DateTime.UtcNow;
    account.Anonymize();
    var afterAnonymize = DateTime.UtcNow;
    
    return account.DeletedAt != null &&
           account.DeletedAt >= beforeAnonymize &&
           account.DeletedAt <= afterAnonymize;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes right-to-erasure processing (Anonymize),
/// all anonymization requirements should be satisfied simultaneously:
/// - Name = "***ANONYMIZED***"
/// - Document is pseudonymized (different from original)
/// - IsActive = false
/// - DeletedAt is set
/// - Transaction records are preserved
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_AllRequirementsShouldBeSatisfied(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    var originalDocumentValue = account.Document.Value;
    
    // Add some transactions
    var numTransactions = (d1 % 3) + 1;
    for (int i = 0; i < numTransactions; i++)
    {
        var amount = Money.Create((d2 % 50) + 10.00m);
        account.AddTransaction(TransactionType.Credit, amount, GenerateRequestId((byte)(d3 + i), (byte)(d4 + i)));
    }
    var transactionCountBefore = account.Transactions.Count;
    
    var beforeAnonymize = DateTime.UtcNow;
    account.Anonymize();
    var afterAnonymize = DateTime.UtcNow;
    
    var nameIsAnonymized = account.Name == "***ANONYMIZED***";
    var documentIsPseudonymized = account.Document.Value != originalDocumentValue;
    var accountIsDeactivated = account.IsActive == false;
    var deletedAtIsSet = account.DeletedAt != null &&
                         account.DeletedAt >= beforeAnonymize &&
                         account.DeletedAt <= afterAnonymize;
    var transactionsPreserved = account.Transactions.Count == transactionCountBefore;
    
    return nameIsAnonymized && 
           documentIsPseudonymized && 
           accountIsDeactivated && 
           deletedAtIsSet && 
           transactionsPreserved;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account with transactions that undergoes anonymization,
/// the transaction amounts and types should remain unchanged.
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_TransactionDetailsShouldBePreserved(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    // Add specific transactions
    var creditAmount = Money.Create((d1 % 100) + 50.00m);
    var debitAmount = Money.Create((d2 % 30) + 1.00m);
    
    account.AddTransaction(TransactionType.Credit, creditAmount, GenerateRequestId(d1, d2));
    account.AddTransaction(TransactionType.Debit, debitAmount, GenerateRequestId(d3, d4));
    
    // Capture transaction details before anonymization
    var transactionsBefore = account.Transactions.Select(t => new 
    { 
        t.Type, 
        Amount = t.Amount.Amount 
    }).ToList();
    
    account.Anonymize();
    
    // Verify transaction details after anonymization
    var transactionsAfter = account.Transactions.Select(t => new 
    { 
        t.Type, 
        Amount = t.Amount.Amount 
    }).ToList();
    
    if (transactionsBefore.Count != transactionsAfter.Count)
        return false;
    
    for (int i = 0; i < transactionsBefore.Count; i++)
    {
        if (transactionsBefore[i].Type != transactionsAfter[i].Type ||
            transactionsBefore[i].Amount != transactionsAfter[i].Amount)
            return false;
    }
    
    return true;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes anonymization,
/// the pseudonymized document should have valid format (11 digits).
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_PseudonymizedDocumentShouldHaveValidFormat(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    account.Anonymize();
    
    var documentValue = account.Document.Value;
    
    // Document should be exactly 11 characters
    var hasCorrectLength = documentValue.Length == 11;
    
    // Document should contain only digits
    var containsOnlyDigits = documentValue.All(char.IsDigit);
    
    return hasCorrectLength && containsOnlyDigits;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes anonymization,
/// the UpdatedAt timestamp should also be set.
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_UpdatedAtShouldBeSet(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    var beforeAnonymize = DateTime.UtcNow;
    account.Anonymize();
    var afterAnonymize = DateTime.UtcNow;
    
    return account.UpdatedAt != null &&
           account.UpdatedAt >= beforeAnonymize &&
           account.UpdatedAt <= afterAnonymize;
}

/// <summary>
/// Feature: bankmore-foundation, Property 24: Data Anonymization
/// **Validates: Requirements 12.4, 12.5**
/// 
/// For any account that undergoes anonymization,
/// the balance calculation should still work correctly with preserved transactions.
/// </summary>
[Property(MaxTest = 25)]
public bool Anonymize_BalanceCalculationShouldStillWork(byte d1, byte d2, byte d3, byte d4)
{
    var account = CreateValidAccount(d1, d2, d3, d4);
    
    // Add transactions
    var creditAmount = (d1 % 100) + 50.00m;
    var debitAmount = (d2 % 30) + 1.00m;
    
    account.AddTransaction(TransactionType.Credit, Money.Create(creditAmount), GenerateRequestId(d1, d2));
    account.AddTransaction(TransactionType.Debit, Money.Create(debitAmount), GenerateRequestId(d3, d4));
    
    var balanceBefore = account.CalculateBalance().Amount;
    
    account.Anonymize();
    
    var balanceAfter = account.CalculateBalance().Amount;
    
    // Balance should remain the same after anonymization
    return balanceBefore == balanceAfter;
}

#endregion
}
