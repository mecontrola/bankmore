using BankMore.Shared.Application.Logger;
using MeControla.Core.Exceptions;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;

namespace BankMore.Shared.Application.Logging;

public sealed class ValidationLogging(ILogger<ValidationLogging> logger)
{
    public void LogValidationFailure(Type commandType, ValidationException exception)
    {
        var errors = string.Join(Environment.NewLine, exception.PropertyErrors.Select(e => $"- {e.Key}: {string.Join(Environment.NewLine, e.Value)}"));

        logger.LogValidationFailed(commandType.Name, errors);
    }

    public void LogValidationSuccess(Type commandType)
        => logger.LogValidationSuccess(commandType.Name);
}
