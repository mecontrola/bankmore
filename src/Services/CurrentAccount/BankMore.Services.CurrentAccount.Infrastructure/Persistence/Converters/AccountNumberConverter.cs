using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Converters;

/// <summary>
/// EF Core value converter for the AccountNumber value object.
/// Converts between AccountNumber and its string representation (XXXX-XXXXX format).
/// </summary>
public sealed class AccountNumberConverter : ValueConverter<AccountNumber, string>
{
  /// <summary>
  /// Initializes a new instance of the <see cref="AccountNumberConverter"/> class.
  /// </summary>
  public AccountNumberConverter()
      : base(accountNumber => accountNumber.Value, value => AccountNumber.Create(value))
  { }
}
