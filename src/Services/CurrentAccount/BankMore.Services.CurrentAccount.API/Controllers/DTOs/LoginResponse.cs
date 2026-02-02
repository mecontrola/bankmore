using System.Text.Json.Serialization;
using BankMore.Shared.Application.HAL;

namespace BankMore.Services.CurrentAccount.API.Controllers.DTOs;

/// <summary>
/// HAL response DTO for successful authentication.
/// </summary>
public class LoginResponse
{
    /// <summary>
    /// The JWT access token for API authentication.
    /// </summary>
    [JsonPropertyName("accessToken")]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// The refresh token for obtaining new access tokens.
    /// </summary>
    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// The number of seconds until the access token expires.
    /// </summary>
    [JsonPropertyName("expiresIn")]
    public int ExpiresIn { get; set; }

    /// <summary>
    /// The token type (always "Bearer").
    /// </summary>
    [JsonPropertyName("tokenType")]
    public string TokenType { get; set; } = "Bearer";

    /// <summary>
    /// The unique identifier (GUID) of the authenticated account.
    /// </summary>
    [JsonPropertyName("accountId")]
    public Guid AccountId { get; set; }

    /// <summary>
    /// HAL links for HATEOAS navigation.
    /// </summary>
    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = [];
}
