using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.CQRS;

public sealed class QueryDispatcher(IServiceProvider serviceProvider)
    : IQueryDispatcher
{
    public async Task<TResult> DispatchAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        var handler = serviceProvider.GetRequiredService(handlerType);

        var method = handlerType.GetMethod(nameof(IQueryHandler<IQuery<TResult>, TResult>.HandleAsync))
                  ?? throw new InvalidOperationException($"Handler for query {query.GetType().Name} does not implement HandleAsync method.");

        return await (Task<TResult>)method.Invoke(handler, [query, cancellationToken])!;
    }
}
