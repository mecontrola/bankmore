using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Converters;

/// <summary>
/// EF Core value converter for the Money value object.
/// Converts between Money and its decimal representation (amount only).
/// Currency is assumed to be BRL for all stored values.
/// </summary>
public class MoneyConverter : ValueConverter<Money, decimal>
{
  /// <summary>
  /// Initializes a new instance of the <see cref="MoneyConverter"/> class.
  /// </summary>
  public MoneyConverter()
      : base(money => money.Amount, value => ConvertToMoney(value))
  { }

  /// <summary>
  /// Converts a decimal value to a Money object.
  /// Handles zero values specially since Money.Create requires positive amounts.
  /// </summary>
  private static Money ConvertToMoney(decimal value)
    => value <= 0
     ? Money.Zero()
     : Money.Create(value);
}
