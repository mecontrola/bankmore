using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.CQRS;

public interface IQueryDispatcher
{
    Task<TResult> DispatchAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken);
}
