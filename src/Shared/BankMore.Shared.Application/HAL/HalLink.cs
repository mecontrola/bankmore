using System.Text.Json.Serialization;

namespace BankMore.Shared.Application.HAL;

/// <summary>
/// Represents a HAL (Hypertext Application Language) link.
/// </summary>
public sealed class HalLink
{
    /// <summary>
    /// The URI of the linked resource.
    /// </summary>
    [JsonPropertyName("href")]
    public string Href { get; set; } = string.Empty;

    /// <summary>
    /// The HTTP method to use when accessing the linked resource.
    /// </summary>
    [JsonPropertyName("method")]
    public string Method { get; set; } = "GET";

    /// <summary>
    /// An optional human-readable title for the link.
    /// </summary>
    [JsonPropertyName("title")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Title { get; set; }
}
