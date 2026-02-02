using System.Text.Json.Serialization;

namespace BankMore.Shared.Application.Responses;

/// <summary>
/// Represents a field-level validation error detail.
/// </summary>
/// <remarks>
/// Implements Requirement 14.3: WHEN validation fails, THE System SHALL return status 400 
/// with field-level error details.
/// </remarks>
public class ValidationErrorDetail
{
    /// <summary>
    /// The name of the field that failed validation.
    /// </summary>
    [JsonPropertyName("field")]
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// The validation error message for this field.
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}
