using System.Threading;
using System.Threading.Tasks;

namespace BankMore.Shared.Application.CQRS;

/// <summary>
/// Unified mediator for dispatching commands and queries.
/// </summary>
public interface IMediator
{
    /// <summary>
    /// Send a command to be processed.
    /// </summary>
    /// <typeparam name="TResult">Type of expected result</typeparam>
    /// <param name="command">Command to be executed</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Command result</returns>
    Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default);

    /// <summary>
    /// Send a query to be processed.
    /// </summary>
    /// <typeparam name="TResult">Type of expected result</typeparam>
    /// <param name="query">Query to be executed</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Query result</returns>
    Task<TResult> SendAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default);
}
