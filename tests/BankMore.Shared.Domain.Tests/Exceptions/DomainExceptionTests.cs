using BankMore.Shared.Domain.Exceptions;
using FluentAssertions;

namespace BankMore.Shared.Domain.Tests.Exceptions;

/// <summary>
/// Unit tests for the DomainException class.
/// Tests exception creation, error type handling, and message propagation.
/// Validates: Requirements 1.4
/// </summary>
public class DomainExceptionTests
{
    #region Constructor Tests - Message and ErrorType

    [Fact]
    public void Constructor_WithMessageOnly_ShouldSetDefaultErrorType()
    {
        // Arrange
        var message = "Test error message";

        // Act
        var exception = new DomainException(message);

        // Assert
        exception.Message.Should().Be(message);
        exception.ErrorType.Should().Be("DOMAIN_ERROR");
    }

    [Fact]
    public void Constructor_WithMessageAndErrorType_ShouldSetBothProperties()
    {
        // Arrange
        var message = "Test error message";
        var errorType = "CUSTOM_ERROR";

        // Act
        var exception = new DomainException(message, errorType);

        // Assert
        exception.Message.Should().Be(message);
        exception.ErrorType.Should().Be(errorType);
    }

    [Theory]
    [InlineData("INVALID_DOCUMENT")]
    [InlineData("DUPLICATE_DOCUMENT")]
    [InlineData("INVALID_ACCOUNT")]
    [InlineData("INACTIVE_ACCOUNT")]
    [InlineData("INVALID_VALUE")]
    [InlineData("INVALID_TYPE")]
    [InlineData("INSUFFICIENT_FUNDS")]
    [InlineData("USER_UNAUTHORIZED")]
    [InlineData("UNAUTHORIZED")]
    [InlineData("MISSING_IDEMPOTENCY_KEY")]
    [InlineData("RATE_LIMIT_EXCEEDED")]
    [InlineData("INTERNAL_ERROR")]
    public void Constructor_WithKnownErrorTypes_ShouldSetErrorTypeCorrectly(string errorType)
    {
        // Arrange
        var message = "Test error message";

        // Act
        var exception = new DomainException(message, errorType);

        // Assert
        exception.ErrorType.Should().Be(errorType);
    }

    [Fact]
    public void Constructor_WithEmptyMessage_ShouldAllowEmptyMessage()
    {
        // Arrange
        var message = string.Empty;

        // Act
        var exception = new DomainException(message);

        // Assert
        exception.Message.Should().BeEmpty();
        exception.ErrorType.Should().Be("DOMAIN_ERROR");
    }

    [Fact]
    public void Constructor_WithNullMessage_ShouldUseDefaultExceptionMessage()
    {
        // Arrange
        string? message = null;

        // Act
        var exception = new DomainException(message!);

        // Assert - .NET provides a default message when null is passed
        exception.Message.Should().NotBeNull();
        exception.ErrorType.Should().Be("DOMAIN_ERROR");
    }

    #endregion

    #region Constructor Tests - With Inner Exception

    [Fact]
    public void Constructor_WithInnerException_ShouldSetAllProperties()
    {
        // Arrange
        var message = "Outer error message";
        var innerException = new InvalidOperationException("Inner error");
        var errorType = "CUSTOM_ERROR";

        // Act
        var exception = new DomainException(message, innerException, errorType);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().Be(innerException);
        exception.ErrorType.Should().Be(errorType);
    }

    [Fact]
    public void Constructor_WithInnerExceptionAndDefaultErrorType_ShouldUseDefaultErrorType()
    {
        // Arrange
        var message = "Outer error message";
        var innerException = new InvalidOperationException("Inner error");

        // Act
        var exception = new DomainException(message, innerException);

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().Be(innerException);
        exception.ErrorType.Should().Be("DOMAIN_ERROR");
    }

    [Fact]
    public void Constructor_WithNullInnerException_ShouldAllowNullInnerException()
    {
        // Arrange
        var message = "Error message";
        Exception? innerException = null;

        // Act
        var exception = new DomainException(message, innerException!, "CUSTOM_ERROR");

        // Assert
        exception.Message.Should().Be(message);
        exception.InnerException.Should().BeNull();
        exception.ErrorType.Should().Be("CUSTOM_ERROR");
    }

    #endregion

    #region Inheritance Tests

    [Fact]
    public void DomainException_ShouldInheritFromException()
    {
        // Arrange & Act
        var exception = new DomainException("Test");

        // Assert
        exception.Should().BeAssignableTo<Exception>();
    }

    [Fact]
    public void DomainException_ShouldBeThrowable()
    {
        // Arrange
        var message = "Test error";
        var errorType = "TEST_ERROR";
        DomainException? thrownException = null;

        // Act
        try
        {
            throw new DomainException(message, errorType);
        }
        catch (DomainException ex)
        {
            thrownException = ex;
        }

        // Assert
        thrownException.Should().NotBeNull();
        thrownException!.Message.Should().Be(message);
        thrownException.ErrorType.Should().Be(errorType);
    }

    [Fact]
    public void DomainException_ShouldBeCatchableAsException()
    {
        // Arrange
        var message = "Test error";
        var errorType = "TEST_ERROR";
        Exception? caughtException = null;

        // Act
        try
        {
            throw new DomainException(message, errorType);
        }
        catch (Exception ex)
        {
            caughtException = ex;
        }

        // Assert
        caughtException.Should().NotBeNull();
        caughtException.Should().BeOfType<DomainException>();
        ((DomainException)caughtException!).ErrorType.Should().Be(errorType);
    }

    #endregion

    #region ErrorType Property Tests

    [Fact]
    public void ErrorType_ShouldBeReadOnly()
    {
        // Arrange
        var exception = new DomainException("Test", "INITIAL_ERROR");

        // Assert - ErrorType should not have a setter (compile-time check)
        // This test verifies the property is accessible and returns the expected value
        exception.ErrorType.Should().Be("INITIAL_ERROR");
    }

    [Fact]
    public void ErrorType_ShouldNotBeNull_WhenDefaultUsed()
    {
        // Arrange & Act
        var exception = new DomainException("Test");

        // Assert
        exception.ErrorType.Should().NotBeNull();
        exception.ErrorType.Should().NotBeEmpty();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void Constructor_WithVeryLongMessage_ShouldHandleCorrectly()
    {
        // Arrange
        var message = new string('x', 10000);

        // Act
        var exception = new DomainException(message);

        // Assert
        exception.Message.Should().Be(message);
        exception.Message.Length.Should().Be(10000);
    }

    [Fact]
    public void Constructor_WithSpecialCharactersInMessage_ShouldHandleCorrectly()
    {
        // Arrange
        var message = "Error: <script>alert('xss')</script> & \"quotes\" 'apostrophes' \n\t\r";

        // Act
        var exception = new DomainException(message);

        // Assert
        exception.Message.Should().Be(message);
    }

    [Fact]
    public void Constructor_WithUnicodeMessage_ShouldHandleCorrectly()
    {
        // Arrange
        var message = "Erro: Saldo insuficiente para débito de R$ 1.000,00 🏦";

        // Act
        var exception = new DomainException(message);

        // Assert
        exception.Message.Should().Be(message);
    }

    [Fact]
    public void Constructor_WithWhitespaceErrorType_ShouldAllowWhitespace()
    {
        // Arrange
        var message = "Test";
        var errorType = "   ";

        // Act
        var exception = new DomainException(message, errorType);

        // Assert
        exception.ErrorType.Should().Be("   ");
    }

    #endregion
}
