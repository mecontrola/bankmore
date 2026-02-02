using System.Text.Json.Serialization;
using BankMore.Shared.Application.HAL;

namespace BankMore.Services.Transfer.API.Controllers.DTOs;

/// <summary>
/// Response DTO for transfer operations with HAL links.
/// </summary>
public class TransferResponse
{
    public int Id { get; set; }
    public Guid TransferId { get; set; }
    public string SourceAccountNumber { get; set; } = string.Empty;
    public string DestinationAccountNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Fee { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime TransferDate { get; set; }

    [JsonPropertyName("_links")]
    public Dictionary<string, HalLink> Links { get; set; } = new();

    public static TransferResponse FromResult(
        Application.Commands.CreateTransferResult result,
        string baseUrl)
    {
        return new TransferResponse
        {
            Id = result.Id,
            TransferId = result.TransferId,
            SourceAccountNumber = result.SourceAccountNumber,
            DestinationAccountNumber = result.DestinationAccountNumber,
            Amount = result.Amount,
            Fee = result.Fee,
            TotalAmount = result.TotalAmount,
            Status = result.Status,
            TransferDate = result.TransferDate,
            Links = CreateLinks(result.Id, result.SourceAccountNumber, result.DestinationAccountNumber, baseUrl)
        };
    }

    public static TransferResponse FromQueryResult(
        Application.Queries.GetTransferResult result,
        string baseUrl)
    {
        return new TransferResponse
        {
            Id = result.Id,
            TransferId = result.TransferId,
            SourceAccountNumber = result.SourceAccountNumber,
            DestinationAccountNumber = result.DestinationAccountNumber,
            Amount = result.Amount,
            Fee = result.Fee,
            TotalAmount = result.TotalAmount,
            Status = result.Status,
            TransferDate = result.TransferDate,
            Links = CreateLinks(result.Id, result.SourceAccountNumber, result.DestinationAccountNumber, baseUrl)
        };
    }

    private static Dictionary<string, HalLink> CreateLinks(
        int id,
        string sourceAccountNumber,
        string destinationAccountNumber,
        string baseUrl)
    {
        return new Dictionary<string, HalLink>
        {
            ["self"] = new HalLink { Href = $"{baseUrl}/api/v1/transfers/{id}", Method = "GET" },
            ["source-account"] = new HalLink { Href = $"{baseUrl}/api/v1/accounts/{sourceAccountNumber}", Method = "GET" },
            ["destination-account"] = new HalLink { Href = $"{baseUrl}/api/v1/accounts/{destinationAccountNumber}", Method = "GET" },
            ["fee-details"] = new HalLink { Href = $"{baseUrl}/api/v1/transfers/{id}/fee", Method = "GET" }
        };
    }
}
