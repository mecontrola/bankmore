using BankMore.Shared.Application.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.CQRS;

public sealed class CommandDispatcher(IServiceProvider serviceProvider)
    : ICommandDispatcher
{
    public async Task<TResult> DispatchAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
        var handler = serviceProvider.GetRequiredService(handlerType);

        var method = handlerType.GetMethod(nameof(ICommandHandler<ICommand<TResult>, TResult>.HandleAsync))
                  ?? throw new InvalidOperationException($"Handler for command {command.GetType().Name} does not implement HandleAsync method.");

        var validatorType = typeof(ValidationBehavior<,>).MakeGenericType(command.GetType(), typeof(TResult));
        var validator = ActivatorUtilities.CreateInstance(serviceProvider, validatorType);

        var validationMethod = validatorType.GetMethod(nameof(ValidationBehavior<ICommand<TResult>, TResult>.HandleAsync))
                            ?? throw new InvalidOperationException($"Validation behavior for command {command.GetType().Name} does not implement HandleAsync method.");

        async Task<TResult> ExecuteHandler()
            => await (Task<TResult>)method.Invoke(handler, [command, cancellationToken])!;

        return await (Task<TResult>)validationMethod.Invoke(validator, [command, (Func<Task<TResult>>)ExecuteHandler, cancellationToken])!;
    }
}
