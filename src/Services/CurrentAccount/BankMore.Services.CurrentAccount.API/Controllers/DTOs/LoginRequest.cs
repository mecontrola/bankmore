using System.ComponentModel.DataAnnotations;

namespace BankMore.Services.CurrentAccount.API.Controllers.DTOs;

/// <summary>
/// Request DTO for user authentication.
/// </summary>
public class LoginRequest
{
    /// <summary>
    /// The CPF document (11 digits) of the account holder.
    /// </summary>
    [Required(ErrorMessage = "Document is required")]
    public string Document { get; set; } = string.Empty;

    /// <summary>
    /// The password for authentication.
    /// </summary>
    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;
}
