using System;
using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.CQRS;

/// <summary>
/// Implementation of the Mediator that unifies the sending of Commands and Queries.
/// </summary>
public sealed class Mediator(ICommandDispatcher commandDispatcher, IQueryDispatcher queryDispatcher) : IMediator
{
    private readonly ICommandDispatcher _commandDispatcher = commandDispatcher ?? throw new ArgumentNullException(nameof(commandDispatcher));
    private readonly IQueryDispatcher _queryDispatcher = queryDispatcher ?? throw new ArgumentNullException(nameof(queryDispatcher));

    /// <inheritdoc />
    public async Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
        => await _commandDispatcher.DispatchAsync(command, cancellationToken);

    /// <inheritdoc />
    public async Task<TResult> SendAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
        => await _queryDispatcher.DispatchAsync(query, cancellationToken);
}
