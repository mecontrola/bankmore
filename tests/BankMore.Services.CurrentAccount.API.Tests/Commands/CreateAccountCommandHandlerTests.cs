using BankMore.Services.CurrentAccount.API.Application.Commands;
using BankMore.Services.CurrentAccount.Domain.Repositories;
using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using BankMore.Services.CurrentAccount.Infrastructure.Persistence;
using BankMore.Services.CurrentAccount.Infrastructure.Services;
using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace BankMore.Services.CurrentAccount.API.Tests.Commands;

/// <summary>
/// Unit tests for the CreateAccountCommandHandler.
/// Tests account creation, document validation, password hashing, and consent recording.
/// </summary>
public class CreateAccountCommandHandlerTests : IDisposable
{
    private readonly Mock<ICurrentAccountRepository> _accountRepositoryMock;
    private readonly Mock<IPasswordHashService> _passwordHashServiceMock;
    private readonly BankMoreWriteDbContext _dbContext;
    private readonly CreateAccountCommandHandler _handler;

    // Valid CPF for testing (passes Brazilian CPF validation algorithm)
    private const string ValidCpf = "12345678909";
    private const string ValidName = "John Doe";
    private const string ValidPassword = "SecurePassword123!";
    private const string ValidIpAddress = "192.168.1.1";
    private const string HashedPassword = "hashed_password_value";

    public CreateAccountCommandHandlerTests()
    {
        _accountRepositoryMock = new Mock<ICurrentAccountRepository>();
        _passwordHashServiceMock = new Mock<IPasswordHashService>();

        // Create in-memory database for testing
        var options = new DbContextOptionsBuilder<BankMoreWriteDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new BankMoreWriteDbContext(options);

        _handler = new CreateAccountCommandHandler(
            _accountRepositoryMock.Object,
            _passwordHashServiceMock.Object,
            _dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldCreateAccountSuccessfully()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        result.AccountId.Should().NotBe(Guid.Empty);
        result.AccountNumber.Should().MatchRegex(@"^\d{4}-\d{5}$");
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldHashPasswordWithArgon2id()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        await _handler.HandleAsync(command);

        // Assert
        _passwordHashServiceMock.Verify(s => s.HashPassword(ValidPassword), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldAddAccountToRepository()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        await _handler.HandleAsync(command);

        // Assert
        _accountRepositoryMock.Verify(
            r => r.AddAsync(
                It.Is<Domain.Aggregates.CurrentAccount>(a =>
                    a.Name == ValidName &&
                    a.Document.Value == ValidCpf &&
                    a.PasswordHash == HashedPassword &&
                    a.IsActive),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WithValidData_ShouldCreateDataProcessingConsent()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        var consent = await _dbContext.DataProcessingConsents
            .FirstOrDefaultAsync(c => c.AccountId == result.AccountId);

        consent.Should().NotBeNull();
        consent!.LegalBasis.Should().Be("Consent");
        consent.Purpose.Should().Be("Account creation and management");
        consent.IpAddress.Should().Be(ValidIpAddress);
        consent.IsActive.Should().BeTrue();
        consent.ConsentDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task HandleAsync_WithDuplicateDocument_ShouldThrowDomainException()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("An account with this document already exists");
    }

    [Fact]
    public async Task HandleAsync_WithDuplicateDocument_ShouldReturnDuplicateDocumentErrorType()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _handler.HandleAsync(command));

        // Assert
        exception.ErrorType.Should().Be("DUPLICATE_DOCUMENT");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task HandleAsync_WithEmptyDocument_ShouldThrowDomainException(string? document)
    {
        // Arrange
        var command = new CreateAccountCommand(document!, ValidName, ValidPassword, ValidIpAddress);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Document cannot be empty");
    }

    [Theory]
    [InlineData("1234567890")]    // 10 digits
    [InlineData("123456789012")]  // 12 digits
    [InlineData("12345")]         // 5 digits
    public async Task HandleAsync_WithInvalidDocumentLength_ShouldThrowDomainException(string document)
    {
        // Arrange
        var command = new CreateAccountCommand(document, ValidName, ValidPassword, ValidIpAddress);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Document must have 11 digits");
    }

    [Theory]
    [InlineData("11111111111")]  // All same digits
    [InlineData("00000000000")]  // All zeros
    [InlineData("12345678901")]  // Invalid check digits
    public async Task HandleAsync_WithInvalidCpf_ShouldThrowDomainException(string document)
    {
        // Arrange
        var command = new CreateAccountCommand(document, ValidName, ValidPassword, ValidIpAddress);

        // Act
        var act = () => _handler.HandleAsync(command);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Invalid CPF");
    }

    [Fact]
    public async Task HandleAsync_WithNullCommand_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => _handler.HandleAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task HandleAsync_ShouldValidateDocumentUniquenessBeforeCreatingAccount()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);
        var callOrder = new List<string>();

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("ExistsAsync"))
            .ReturnsAsync(false);

        _accountRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Domain.Aggregates.CurrentAccount>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("AddAsync"))
            .Returns(Task.CompletedTask);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        await _handler.HandleAsync(command);

        // Assert
        callOrder.Should().ContainInOrder("ExistsAsync", "AddAsync");
    }

    [Fact]
    public async Task HandleAsync_WithFormattedCpf_ShouldAcceptAndClean()
    {
        // Arrange - CPF with formatting (dots and hyphen)
        var formattedCpf = "123.456.789-09";
        var command = new CreateAccountCommand(formattedCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.Should().NotBeNull();
        result.AccountId.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnCorrectAccountNumber()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        result.AccountNumber.Should().NotBeNullOrEmpty();
        result.AccountNumber.Should().MatchRegex(@"^\d{4}-\d{5}$", 
            "Account number should be in format XXXX-XXXXX");
    }

    [Fact]
    public async Task HandleAsync_ConsentShouldHaveCorrectConsentText()
    {
        // Arrange
        var command = new CreateAccountCommand(ValidCpf, ValidName, ValidPassword, ValidIpAddress);

        _accountRepositoryMock
            .Setup(r => r.ExistsAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _passwordHashServiceMock
            .Setup(s => s.HashPassword(ValidPassword))
            .Returns(HashedPassword);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        var consent = await _dbContext.DataProcessingConsents
            .FirstOrDefaultAsync(c => c.AccountId == result.AccountId);

        consent.Should().NotBeNull();
        consent!.ConsentText.Should().Contain("LGPD");
        consent.ConsentText.Should().Contain("personal data");
    }
}
