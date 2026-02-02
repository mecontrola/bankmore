using BankMore.Shared.Application.CQRS;
using BankMore.Shared.Application.Logging;
using FluentValidation;
using MeControla.Core.Exceptions;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.Behaviors;

/// <summary>
/// Pipeline behavior para validação de comandos usando FluentValidation.
/// </summary>
/// <typeparam name="TCommand">Tipo do comando.</typeparam>
/// <typeparam name="TResult">Tipo do resultado.</typeparam>
public sealed class ValidationBehavior<TCommand, TResult>(IValidator<TCommand> validator, ValidationLogging logger)
    : ICommand<TResult>
    where TCommand : class
{
    public async Task<TResult> HandleAsync(TCommand command, Func<Task<TResult>> next, CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);

        if (!validationResult.IsValid)
        {
            var exception = new ValidationException<TCommand>(validationResult);

            logger.LogValidationFailure(typeof(TCommand), exception);

            throw exception;
        }

        logger.LogValidationSuccess(typeof(TCommand));

        return await next();
    }
}
