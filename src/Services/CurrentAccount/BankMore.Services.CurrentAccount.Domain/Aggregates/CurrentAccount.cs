using BankMore.Services.CurrentAccount.Domain.Entities;
using BankMore.Services.CurrentAccount.Domain.Enums;
using BankMore.Services.CurrentAccount.Domain.Events;
using BankMore.Services.CurrentAccount.Domain.Exceptions;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Shared.Domain;
using BankMore.Shared.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BankMore.Services.CurrentAccount.Domain.Aggregates;

/// <summary>
/// Represents a current bank account aggregate root.
/// This is the main aggregate for managing account operations including transactions,
/// balance calculations, and LGPD compliance features.
/// </summary>
public class CurrentAccount : Entity, IAggregateRoot
{
    /// <summary>
    /// Gets the unique account identifier (GUID).
    /// </summary>
    public Guid AccountId { get; private set; }

    /// <summary>
    /// Gets the account number in format XXXX-XXXXX.
    /// </summary>
    public AccountNumber AccountNumber { get; private set; } = null!;

    /// <summary>
    /// Gets the account holder's name.
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Gets the account holder's document (CPF).
    /// </summary>
    public Document Document { get; private set; } = null!;

    /// <summary>
    /// Gets the hashed password for authentication.
    /// </summary>
    public string PasswordHash { get; private set; } = null!;

    /// <summary>
    /// Gets a value indicating whether the account is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Gets the UTC date and time when the account was created.
    /// </summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>
    /// Gets the UTC date and time when the account was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>
    /// Gets the UTC date and time when the account was deleted (anonymized).
    /// </summary>
    public DateTime? DeletedAt { get; private set; }

    private readonly List<Transaction> _transactions = [];

    /// <summary>
    /// Gets the collection of transactions associated with this account.
    /// </summary>
    public IReadOnlyCollection<Transaction> Transactions => _transactions.AsReadOnly();

    /// <summary>
    /// Private constructor for EF Core.
    /// </summary>
    private CurrentAccount() { }

    /// <summary>
    /// Creates a new CurrentAccount instance with the specified parameters.
    /// </summary>
    /// <param name="name">The account holder's name.</param>
    /// <param name="document">The account holder's document (CPF).</param>
    /// <param name="passwordHash">The hashed password for authentication.</param>
    /// <returns>A new CurrentAccount instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when name, document, or passwordHash is null.</exception>
    /// <exception cref="ArgumentException">Thrown when name or passwordHash is empty or whitespace.</exception>
    public static CurrentAccount Create(
        string name,
        Document document,
        string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be null or empty.", nameof(name));

        ArgumentNullException.ThrowIfNull(document);

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("PasswordHash cannot be null or empty.", nameof(passwordHash));

        var account = new CurrentAccount
        {
            AccountId = Guid.NewGuid(),
            AccountNumber = AccountNumber.Generate(),
            Name = name,
            Document = document,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        account.AddDomainEvent(new AccountCreatedEvent(account.AccountId, account.AccountNumber.Value));

        return account;
    }

    /// <summary>
    /// Deactivates the account, preventing any further operations.
    /// </summary>
    /// <exception cref="DomainException">Thrown when the account is already inactive.</exception>
    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("Account is already inactive", "ACCOUNT_INACTIVE");

        IsActive = false;
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new AccountDeactivatedEvent(AccountId));
    }

    /// <summary>
    /// Adds a transaction to the account.
    /// For debit transactions, validates that sufficient funds are available.
    /// </summary>
    /// <param name="type">The type of transaction (Credit or Debit).</param>
    /// <param name="amount">The monetary amount of the transaction.</param>
    /// <param name="requestId">The unique request identifier for idempotency.</param>
    /// <param name="description">Optional description of the transaction.</param>
    /// <exception cref="DomainException">Thrown when the account is inactive.</exception>
    /// <exception cref="InsufficientFundsException">Thrown when a debit exceeds the available balance.</exception>
    /// <exception cref="ArgumentNullException">Thrown when amount is null.</exception>
    /// <exception cref="ArgumentException">Thrown when requestId is null or empty.</exception>
    public void AddTransaction(TransactionType type, Money amount, string requestId, string? description = null)
    {
        if (!IsActive)
            throw new DomainException("Cannot add transaction to inactive account", "ACCOUNT_INACTIVE");

        ArgumentNullException.ThrowIfNull(amount);

        if (string.IsNullOrWhiteSpace(requestId))
            throw new ArgumentException("RequestId cannot be null or empty.", nameof(requestId));

        if (type == TransactionType.Debit)
        {
            var balance = CalculateBalance();
            if (balance.Amount < amount.Amount)
                throw new InsufficientFundsException(balance, amount);
        }

        var transaction = Transaction.Create(AccountId, type, amount, requestId, description);
        _transactions.Add(transaction);
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new TransactionAddedEvent(AccountId, transaction.Id, type, amount));
    }

    /// <summary>
    /// Calculates the current balance of the account.
    /// Balance = sum of credits - sum of debits.
    /// </summary>
    /// <returns>The current balance as a Money value object.</returns>
    public Money CalculateBalance()
    {
        var credits = _transactions.Where(t => t.Type == TransactionType.Credit)
                                   .Sum(t => t.Amount.Amount);

        var debits = _transactions.Where(t => t.Type == TransactionType.Debit)
                                  .Sum(t => t.Amount.Amount);

        var balance = credits - debits;

        // Return zero if balance is zero or negative (shouldn't happen with proper validation)
        return balance <= 0 ? Money.Zero() : Money.Create(balance);
    }

    /// <summary>
    /// Anonymizes the account for LGPD compliance (right to erasure).
    /// Replaces personal data while preserving transaction records.
    /// Name is replaced with "***ANONYMIZED***" and document is pseudonymized using SHA-256.
    /// </summary>
    public void Anonymize()
    {
        var originalDocumentValue = Document.Value;
        Name = "***ANONYMIZED***";
        Document = Document.CreatePseudonymized(originalDocumentValue);
        IsActive = false;
        DeletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }
}
