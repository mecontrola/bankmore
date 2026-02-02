using System.Text.Json.Serialization;
using BankMore.Services.Fee.API.Application.Queries;
using BankMore.Shared.Application.HAL;

namespace BankMore.Services.Fee.API.Controllers.DTOs;

/// <summary>
/// Response DTO for fee details with HAL links.
/// </summary>
public class FeeResponse
{
    public Guid TransferId { get; set; }
    public Guid AccountId { get; set; }
    public decimal FeeAmount { get; set; }
    public DateTime FeeDate { get; set; }
    public string Description { get; set; } = null!;

    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = new();

    public static FeeResponse FromResult(GetFeeResult result, string baseUrl)
    {
        return new FeeResponse
        {
            TransferId = result.TransferId,
            AccountId = result.AccountId,
            FeeAmount = result.FeeAmount,
            FeeDate = result.FeeDate,
            Description = result.Description,
            Links = new Dictionary<string, HalLink>
            {
                ["self"] = new HalLink
                {
                    Href = $"{baseUrl}/api/v1/fees/{result.TransferId}",
                    Method = "GET"
                },
                ["transfer"] = new HalLink
                {
                    Href = $"{baseUrl}/api/v1/transfers/{result.TransferId}",
                    Method = "GET",
                    Title = "Related transfer"
                },
                ["account"] = new HalLink
                {
                    Href = $"{baseUrl}/api/v1/accounts/{result.AccountId}",
                    Method = "GET",
                    Title = "Charged account"
                }
            }
        };
    }
}
