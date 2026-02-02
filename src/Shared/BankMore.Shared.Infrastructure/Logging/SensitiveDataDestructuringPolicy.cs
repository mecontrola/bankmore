using Serilog.Core;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BankMore.Shared.Infrastructure.Logging;

/// <summary>
/// Serilog destructuring policy that automatically masks sensitive data when logging.
/// </summary>
/// <remarks>
/// Implements Requirement 2.5: WHEN logging sensitive data, THE System SHALL mask personal information.
/// This policy intercepts objects being logged and masks sensitive fields like CPF, email, and phone.
/// </remarks>
public class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    /// <summary>
    /// Property names that should be treated as CPF values and masked accordingly.
    /// </summary>
    private static readonly HashSet<string> CpfPropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "cpf",
        "document",
        "documentnumber",
        "document_number",
        "taxpayerid",
        "taxpayer_id"
    };

    /// <summary>
    /// Property names that should be treated as email values and masked accordingly.
    /// </summary>
    private static readonly HashSet<string> EmailPropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "email",
        "emailaddress",
        "email_address",
        "mail"
    };

    /// <summary>
    /// Property names that should be treated as phone values and masked accordingly.
    /// </summary>
    private static readonly HashSet<string> PhonePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "phone",
        "phonenumber",
        "phone_number",
        "telephone",
        "mobile",
        "cellphone",
        "cell_phone"
    };

    /// <summary>
    /// Attempts to destructure the given value, masking sensitive data if applicable.
    /// </summary>
    /// <param name="value">The value to destructure.</param>
    /// <param name="propertyValueFactory">Factory for creating log event property values.</param>
    /// <param name="result">The resulting log event property value.</param>
    /// <returns>True if the value was destructured by this policy; otherwise, false.</returns>
    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out LogEventPropertyValue? result)
    {
        result = null;

        if (value is null)
        {
            return false;
        }

        // Handle SensitiveData wrapper types
        if (value is SensitiveCpf sensitiveCpf)
        {
            result = new ScalarValue(DataMasker.MaskCpf(sensitiveCpf.Value));
            return true;
        }

        if (value is SensitiveEmail sensitiveEmail)
        {
            result = new ScalarValue(DataMasker.MaskEmail(sensitiveEmail.Value));
            return true;
        }

        if (value is SensitivePhone sensitivePhone)
        {
            result = new ScalarValue(DataMasker.MaskPhone(sensitivePhone.Value));
            return true;
        }

        // Handle objects with sensitive properties
        var type = value.GetType();

        // Skip primitive types and strings
        if (type.IsPrimitive || type == typeof(string) || type == typeof(decimal) || type.IsEnum)
        {
            return false;
        }

        // Check if the type has any sensitive properties
        var properties = type.GetProperties()
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .ToList();

        var hasSensitiveProperties = properties.Any(p =>
            CpfPropertyNames.Contains(p.Name) ||
            EmailPropertyNames.Contains(p.Name) ||
            PhonePropertyNames.Contains(p.Name));

        if (!hasSensitiveProperties)
        {
            return false;
        }

        // Destructure with masking
        var logEventProperties = new List<LogEventProperty>();

        foreach (var property in properties)
        {
            try
            {
                var propertyValue = property.GetValue(value);
                var stringValue = propertyValue?.ToString();

                LogEventPropertyValue maskedValue;

                if (CpfPropertyNames.Contains(property.Name))
                {
                    maskedValue = new ScalarValue(DataMasker.MaskCpf(stringValue));
                }
                else if (EmailPropertyNames.Contains(property.Name))
                {
                    maskedValue = new ScalarValue(DataMasker.MaskEmail(stringValue));
                }
                else if (PhonePropertyNames.Contains(property.Name))
                {
                    maskedValue = new ScalarValue(DataMasker.MaskPhone(stringValue));
                }
                else
                {
                    maskedValue = propertyValueFactory.CreatePropertyValue(propertyValue, destructureObjects: true);
                }

                logEventProperties.Add(new LogEventProperty(property.Name, maskedValue));
            }
            catch
            {
                // Skip properties that throw exceptions when accessed
            }
        }

        result = new StructureValue(logEventProperties, type.Name);
        return true;
    }
}

/// <summary>
/// Wrapper type for CPF values that should be automatically masked when logged.
/// </summary>
/// <remarks>
/// Use this type to wrap CPF values that will be logged, ensuring automatic masking.
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="SensitiveCpf"/> struct.
/// </remarks>
/// <param name="value">The CPF value to wrap.</param>
public readonly struct SensitiveCpf(string? value)
{
    /// <summary>
    /// Gets the raw CPF value.
    /// </summary>
    public string? Value { get; } = value;

    /// <summary>
    /// Returns the masked representation of the CPF.
    /// </summary>
    /// <returns>The masked CPF string.</returns>
    public override string ToString() => DataMasker.MaskCpf(Value) ?? string.Empty;

    /// <summary>
    /// Implicitly converts a string to a SensitiveCpf.
    /// </summary>
    /// <param name="value">The string value to convert.</param>
    public static implicit operator SensitiveCpf(string? value) => new(value);
}

/// <summary>
/// Wrapper type for email values that should be automatically masked when logged.
/// </summary>
/// <remarks>
/// Use this type to wrap email values that will be logged, ensuring automatic masking.
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="SensitiveEmail"/> struct.
/// </remarks>
/// <param name="value">The email value to wrap.</param>
public readonly struct SensitiveEmail(string? value)
{
    /// <summary>
    /// Gets the raw email value.
    /// </summary>
    public string? Value { get; } = value;

    /// <summary>
    /// Returns the masked representation of the email.
    /// </summary>
    /// <returns>The masked email string.</returns>
    public override string ToString() => DataMasker.MaskEmail(Value) ?? string.Empty;

    /// <summary>
    /// Implicitly converts a string to a SensitiveEmail.
    /// </summary>
    /// <param name="value">The string value to convert.</param>
    public static implicit operator SensitiveEmail(string? value) => new(value);
}

/// <summary>
/// Wrapper type for phone values that should be automatically masked when logged.
/// </summary>
/// <remarks>
/// Use this type to wrap phone values that will be logged, ensuring automatic masking.
/// </remarks>
/// <remarks>
/// Initializes a new instance of the <see cref="SensitivePhone"/> struct.
/// </remarks>
/// <param name="value">The phone value to wrap.</param>
public readonly struct SensitivePhone(string? value)
{
    /// <summary>
    /// Gets the raw phone value.
    /// </summary>
    public string? Value { get; } = value;

    /// <summary>
    /// Returns the masked representation of the phone number.
    /// </summary>
    /// <returns>The masked phone string.</returns>
    public override string ToString() => DataMasker.MaskPhone(Value) ?? string.Empty;

    /// <summary>
    /// Implicitly converts a string to a SensitivePhone.
    /// </summary>
    /// <param name="value">The string value to convert.</param>
    public static implicit operator SensitivePhone(string? value) => new(value);
}
