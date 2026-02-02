using Microsoft.Extensions.Logging;

namespace BankMore.Shared.Application.Logger;

public static partial class ValidationLogger
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Validation failed for {commandTypeName}. Errors: {ValidationErrors}")]
    public static partial void LogValidationFailed(this ILogger logger, string commandTypeName, string validationErrors);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Validation success for command {CommandTypeName}.")]
    public static partial void LogValidationSuccess(this ILogger logger, string commandTypeName);
}
