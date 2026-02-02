using System;

namespace BankMore.Shared.Domain.Exceptions;

/// <summary>
/// Exception thrown when a domain rule or business invariant is violated.
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    /// Gets the type of error that occurred.
    /// Used for categorizing errors in API responses.
    /// </summary>
    public string ErrorType { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DomainException"/> class.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="errorType">The type of error. Defaults to "DOMAIN_ERROR".</param>
    public DomainException(string message, string errorType = "DOMAIN_ERROR")
        : base(message)
        => ErrorType = errorType;

    /// <summary>
    /// Initializes a new instance of the <see cref="DomainException"/> class with an inner exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    /// <param name="errorType">The type of error. Defaults to "DOMAIN_ERROR".</param>
    public DomainException(string message, Exception innerException, string errorType = "DOMAIN_ERROR")
        : base(message, innerException)
        => ErrorType = errorType;
}
