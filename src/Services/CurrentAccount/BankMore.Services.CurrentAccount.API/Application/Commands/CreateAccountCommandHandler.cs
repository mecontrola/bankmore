using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence.Entities;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Domain.Exceptions;
using CurrentAccountEntity = BankMore.Services.CurrentAccount.Domain.Aggregates.CurrentAccount;

namespace BankMore.Services.CurrentAccount.API.Application.Commands;

/// <summary>
/// Handler for the CreateAccountCommand.
/// Creates a new current account with document validation, password hashing,
/// and LGPD consent recording.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="CreateAccountCommandHandler"/> class.
/// </remarks>
/// <param name="accountRepository">The repository for account operations.</param>
/// <param name="passwordHashService">The service for password hashing.</param>
/// <param name="dbContext">The database context for saving consent records.</param>
public class CreateAccountCommandHandler(ICurrentAccountRepository accountRepository, IPasswordHashService passwordHashService, BankMoreWriteDbContext dbContext)
    : ICommandHandler<CreateAccountCommand, CreateAccountResult>
{
    private readonly ICurrentAccountRepository _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
    private readonly IPasswordHashService _passwordHashService = passwordHashService ?? throw new ArgumentNullException(nameof(passwordHashService));
    private readonly BankMoreWriteDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

    /// <summary>
    /// Handles the account creation command.
    /// </summary>
    /// <param name="command">The command containing account creation details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result containing the created account's ID and account number.</returns>
    /// <exception cref="DomainException">Thrown when the document is invalid or already exists.</exception>
    public async Task<CreateAccountResult> HandleAsync(CreateAccountCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Validate and create Document value object (validates CPF format)
        var document = Document.Create(command.Document);

        // Check for document uniqueness
        var documentExists = await _accountRepository.ExistsAsync(document, cancellationToken);
        if (documentExists)
        {
            throw new DomainException("An account with this document already exists", "DUPLICATE_DOCUMENT");
        }

        // Hash the password using Argon2id
        var passwordHash = _passwordHashService.HashPassword(command.Password);

        // Create the account aggregate
        var account = CurrentAccountEntity.Create(command.Name, document, passwordHash);

        // Save the account
        await _accountRepository.AddAsync(account, cancellationToken);

        // Create and save the data processing consent record for LGPD compliance
        var consent = DataProcessingConsent.Create(
            accountId: account.AccountId,
            legalBasis: LgpdLegalBasis.Consent,
            purpose: "Account creation and management",
            ipAddress: command.IpAddress,
            consentText: "I consent to the processing of my personal data for account creation and management purposes in accordance with LGPD.");

        _dbContext.DataProcessingConsents.Add(consent);

        // Save all changes in a single transaction
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new(account.AccountId, account.AccountNumber.Value);
    }
}
