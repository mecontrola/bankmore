using BankMore.Shared.Application.HAL;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BankMore.Shared.Application.Responses;

/// <summary>
/// Represents a standardized error response following the BankMore API error format.
/// Includes support for HAL links and field-level validation details.
/// </summary>
/// <remarks>
/// Implements Requirements 14.1: WHEN an error occurs, THE System SHALL return a standardized 
/// error response with type, message, details, timestamp, path, and correlation ID.
/// </remarks>
public class ErrorResponse
{
    /// <summary>
    /// The type of error that occurred (e.g., INVALID_DOCUMENT, INSUFFICIENT_FUNDS, INTERNAL_ERROR).
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// A human-readable message describing the error.
    /// </summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Additional details about the error, typically used for field-level validation errors.
    /// </summary>
    [JsonPropertyName("details")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Details { get; set; }

    /// <summary>
    /// The UTC timestamp when the error occurred.
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The request path that caused the error.
    /// </summary>
    [JsonPropertyName("path")]
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// The correlation ID for tracking the request across services.
    /// </summary>
    [JsonPropertyName("correlationId")]
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Optional HAL links for HATEOAS navigation.
    /// </summary>
    [JsonPropertyName("_links")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, HalLink>? Links { get; set; }
}
