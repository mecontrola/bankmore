using BankMore.Services.CurrentAccount.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.Converters;

/// <summary>
/// EF Core value converter for the Document value object.
/// Converts between Document and its string representation (11-digit CPF).
/// </summary>
public class DocumentConverter : ValueConverter<Document, string>
{
  /// <summary>
  /// Initializes a new instance of the <see cref="DocumentConverter"/> class.
  /// </summary>
  public DocumentConverter()
      : base(document => document.Value, value => ConvertToDocument(value))
  { }

  /// <summary>
  /// Converts a string value to a Document.
  /// Handles the special case of anonymized documents (all zeros).
  /// </summary>
  private static Document ConvertToDocument(string value)
    => value == "00000000000"
     ? Document.CreateAnonymized()
     : Document.Create(value);
}
