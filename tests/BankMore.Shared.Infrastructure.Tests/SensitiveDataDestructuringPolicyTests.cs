using BankMore.Shared.Infrastructure.Logging;
using FluentAssertions;
using Serilog;
using Serilog.Events;

namespace BankMore.Shared.Infrastructure.Tests;

/// <summary>
/// Unit tests for the SensitiveDataDestructuringPolicy and sensitive wrapper types.
/// </summary>
/// <remarks>
/// Validates Requirement 2.5: WHEN logging sensitive data, THE System SHALL mask personal information.
/// </remarks>
public class SensitiveDataDestructuringPolicyTests
{
    #region SensitiveCpf Tests

    [Theory]
    [InlineData("12345678901", "123***01")]
    [InlineData("123.456.789-01", "123***01")]
    public void SensitiveCpf_ToString_ShouldReturnMaskedValue(string cpf, string expected)
    {
        // Arrange
        var sensitiveCpf = new SensitiveCpf(cpf);

        // Act
        var result = sensitiveCpf.ToString();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void SensitiveCpf_ImplicitConversion_ShouldWork()
    {
        // Arrange & Act
        SensitiveCpf sensitiveCpf = "12345678901";

        // Assert
        sensitiveCpf.Value.Should().Be("12345678901");
        sensitiveCpf.ToString().Should().Be("123***01");
    }

    [Fact]
    public void SensitiveCpf_WithNull_ShouldHandleGracefully()
    {
        // Arrange
        var sensitiveCpf = new SensitiveCpf(null);

        // Act
        var result = sensitiveCpf.ToString();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region SensitiveEmail Tests

    [Theory]
    [InlineData("john@example.com", "j***@example.com")]
    [InlineData("test.user@domain.org", "t***@domain.org")]
    public void SensitiveEmail_ToString_ShouldReturnMaskedValue(string email, string expected)
    {
        // Arrange
        var sensitiveEmail = new SensitiveEmail(email);

        // Act
        var result = sensitiveEmail.ToString();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void SensitiveEmail_ImplicitConversion_ShouldWork()
    {
        // Arrange & Act
        SensitiveEmail sensitiveEmail = "user@test.com";

        // Assert
        sensitiveEmail.Value.Should().Be("user@test.com");
        sensitiveEmail.ToString().Should().Be("u***@test.com");
    }

    [Fact]
    public void SensitiveEmail_WithNull_ShouldHandleGracefully()
    {
        // Arrange
        var sensitiveEmail = new SensitiveEmail(null);

        // Act
        var result = sensitiveEmail.ToString();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region SensitivePhone Tests

    [Theory]
    [InlineData("11987654321", "***-***-4321")]
    [InlineData("+55 11 98765-4321", "***-***-4321")]
    public void SensitivePhone_ToString_ShouldReturnMaskedValue(string phone, string expected)
    {
        // Arrange
        var sensitivePhone = new SensitivePhone(phone);

        // Act
        var result = sensitivePhone.ToString();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void SensitivePhone_ImplicitConversion_ShouldWork()
    {
        // Arrange & Act
        SensitivePhone sensitivePhone = "11987654321";

        // Assert
        sensitivePhone.Value.Should().Be("11987654321");
        sensitivePhone.ToString().Should().Be("***-***-4321");
    }

    [Fact]
    public void SensitivePhone_WithNull_ShouldHandleGracefully()
    {
        // Arrange
        var sensitivePhone = new SensitivePhone(null);

        // Act
        var result = sensitivePhone.ToString();

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region Destructuring Policy Tests

    [Fact]
    public void DestructuringPolicy_WithSensitiveCpf_ShouldMaskValue()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var sensitiveCpf = new SensitiveCpf("12345678901");
        var factory = new TestPropertyValueFactory();

        // Act
        var result = policy.TryDestructure(sensitiveCpf, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeTrue();
        logEventPropertyValue.Should().NotBeNull();
        logEventPropertyValue!.ToString().Should().Contain("123***01");
    }

    [Fact]
    public void DestructuringPolicy_WithSensitiveEmail_ShouldMaskValue()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var sensitiveEmail = new SensitiveEmail("john@example.com");
        var factory = new TestPropertyValueFactory();

        // Act
        var result = policy.TryDestructure(sensitiveEmail, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeTrue();
        logEventPropertyValue.Should().NotBeNull();
        logEventPropertyValue!.ToString().Should().Contain("j***@example.com");
    }

    [Fact]
    public void DestructuringPolicy_WithSensitivePhone_ShouldMaskValue()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var sensitivePhone = new SensitivePhone("11987654321");
        var factory = new TestPropertyValueFactory();

        // Act
        var result = policy.TryDestructure(sensitivePhone, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeTrue();
        logEventPropertyValue.Should().NotBeNull();
        logEventPropertyValue!.ToString().Should().Contain("***-***-4321");
    }

    [Fact]
    public void DestructuringPolicy_WithNull_ShouldReturnFalse()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var factory = new TestPropertyValueFactory();

        // Act
        var result = policy.TryDestructure(null!, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeFalse();
        logEventPropertyValue.Should().BeNull();
    }

    [Fact]
    public void DestructuringPolicy_WithPrimitiveType_ShouldReturnFalse()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var factory = new TestPropertyValueFactory();

        // Act
        var result = policy.TryDestructure(42, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeFalse();
        logEventPropertyValue.Should().BeNull();
    }

    [Fact]
    public void DestructuringPolicy_WithString_ShouldReturnFalse()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var factory = new TestPropertyValueFactory();

        // Act
        var result = policy.TryDestructure("test string", factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeFalse();
        logEventPropertyValue.Should().BeNull();
    }

    [Fact]
    public void DestructuringPolicy_WithObjectContainingCpfProperty_ShouldMaskCpf()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var factory = new TestPropertyValueFactory();
        var testObject = new TestObjectWithCpf { Cpf = "12345678901", Name = "John Doe" };

        // Act
        var result = policy.TryDestructure(testObject, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeTrue();
        logEventPropertyValue.Should().NotBeNull();
        var structureValue = logEventPropertyValue as StructureValue;
        structureValue.Should().NotBeNull();
        
        var cpfProperty = structureValue!.Properties.FirstOrDefault(p => p.Name == "Cpf");
        cpfProperty.Should().NotBeNull();
        cpfProperty!.Value.ToString().Should().Contain("123***01");
    }

    [Fact]
    public void DestructuringPolicy_WithObjectContainingEmailProperty_ShouldMaskEmail()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var factory = new TestPropertyValueFactory();
        var testObject = new TestObjectWithEmail { Email = "john@example.com", Name = "John Doe" };

        // Act
        var result = policy.TryDestructure(testObject, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeTrue();
        logEventPropertyValue.Should().NotBeNull();
        var structureValue = logEventPropertyValue as StructureValue;
        structureValue.Should().NotBeNull();
        
        var emailProperty = structureValue!.Properties.FirstOrDefault(p => p.Name == "Email");
        emailProperty.Should().NotBeNull();
        emailProperty!.Value.ToString().Should().Contain("j***@example.com");
    }

    [Fact]
    public void DestructuringPolicy_WithObjectContainingPhoneProperty_ShouldMaskPhone()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var factory = new TestPropertyValueFactory();
        var testObject = new TestObjectWithPhone { Phone = "11987654321", Name = "John Doe" };

        // Act
        var result = policy.TryDestructure(testObject, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeTrue();
        logEventPropertyValue.Should().NotBeNull();
        var structureValue = logEventPropertyValue as StructureValue;
        structureValue.Should().NotBeNull();
        
        var phoneProperty = structureValue!.Properties.FirstOrDefault(p => p.Name == "Phone");
        phoneProperty.Should().NotBeNull();
        phoneProperty!.Value.ToString().Should().Contain("***-***-4321");
    }

    [Fact]
    public void DestructuringPolicy_WithObjectWithoutSensitiveProperties_ShouldReturnFalse()
    {
        // Arrange
        var policy = new SensitiveDataDestructuringPolicy();
        var factory = new TestPropertyValueFactory();
        var testObject = new TestObjectWithoutSensitiveData { Name = "John Doe", Age = 30 };

        // Act
        var result = policy.TryDestructure(testObject, factory, out var logEventPropertyValue);

        // Assert
        result.Should().BeFalse();
        logEventPropertyValue.Should().BeNull();
    }

    #endregion

    #region Test Helper Classes

    private class TestObjectWithCpf
    {
        public string? Cpf { get; set; }
        public string? Name { get; set; }
    }

    private class TestObjectWithEmail
    {
        public string? Email { get; set; }
        public string? Name { get; set; }
    }

    private class TestObjectWithPhone
    {
        public string? Phone { get; set; }
        public string? Name { get; set; }
    }

    private class TestObjectWithoutSensitiveData
    {
        public string? Name { get; set; }
        public int Age { get; set; }
    }

    private class TestPropertyValueFactory : Serilog.Core.ILogEventPropertyValueFactory
    {
        public LogEventPropertyValue CreatePropertyValue(object? value, bool destructureObjects = false)
        {
            return new ScalarValue(value);
        }
    }

    #endregion
}