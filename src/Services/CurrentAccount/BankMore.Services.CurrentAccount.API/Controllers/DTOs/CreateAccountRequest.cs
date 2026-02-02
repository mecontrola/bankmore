using System.ComponentModel.DataAnnotations;

namespace BankMore.Services.CurrentAccount.API.Controllers.DTOs;

/// <summary>
/// Request DTO for creating a new account.
/// </summary>
public class CreateAccountRequest
{
    /// <summary>
    /// The CPF document (11 digits) of the account holder.
    /// </summary>
    [Required(ErrorMessage = "Document is required")]
    [StringLength(14, MinimumLength = 11, ErrorMessage = "Document must be 11 digits (or formatted CPF)")]
    public string Document { get; set; } = string.Empty;

    /// <summary>
    /// The name of the account holder.
    /// </summary>
    [Required(ErrorMessage = "Name is required")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 200 characters")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The password for authentication.
    /// </summary>
    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    public string Password { get; set; } = string.Empty;
}
