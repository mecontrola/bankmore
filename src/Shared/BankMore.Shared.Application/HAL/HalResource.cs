using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BankMore.Shared.Application.HAL;

/// <summary>
/// Base class for HAL (Hypertext Application Language) resources.
/// Provides HATEOAS support with _links and _embedded properties.
/// </summary>
public sealed class HalResource
{
    /// <summary>
    /// Dictionary of links associated with this resource.
    /// Serialized as "_links" in JSON output.
    /// </summary>
    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = [];

    /// <summary>
    /// Dictionary of embedded resources.
    /// Serialized as "_embedded" in JSON output.
    /// Only included in serialization when not null.
    /// </summary>
    [JsonPropertyName("_embedded")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, object>? Embedded { get; set; }

    /// <summary>
    /// Adds a link to this resource.
    /// </summary>
    /// <param name="rel">The relation type (e.g., "self", "next", "account").</param>
    /// <param name="href">The URI of the linked resource.</param>
    /// <param name="method">The HTTP method to use (defaults to "GET").</param>
    /// <param name="title">An optional human-readable title for the link.</param>
    public void AddLink(string rel, string href, string method = "GET", string? title = null)
        => Links[rel] = new HalLink { Href = href, Method = method, Title = title };

    /// <summary>
    /// Adds a self link to this resource.
    /// </summary>
    /// <param name="href">The URI of this resource.</param>
    public void AddSelfLink(string href)
        => AddLink("self", href);
}
