namespace BankMore.Services.Transfer.Infrastructure.Persistence;

/// <summary>
/// Interface for read-only database operations using Dapper.
/// Provides optimized query execution for CQRS read operations.
/// </summary>
public interface IReadDbContext
{
    /// <summary>
    /// Executes a query and returns a collection of results.
    /// </summary>
    /// <typeparam name="T">The type of the result objects.</typeparam>
    /// <param name="sql">The SQL query to execute.</param>
    /// <param name="param">Optional parameters for the query.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A collection of results.</returns>
    Task<IEnumerable<T>> QueryAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query and returns the first result or default value.
    /// </summary>
    /// <typeparam name="T">The type of the result object.</typeparam>
    /// <param name="sql">The SQL query to execute.</param>
    /// <param name="param">Optional parameters for the query.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The first result or default value if no results found.</returns>
    Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query and returns a single result.
    /// </summary>
    /// <typeparam name="T">The type of the result object.</typeparam>
    /// <param name="sql">The SQL query to execute.</param>
    /// <param name="param">Optional parameters for the query.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The single result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the query returns no results or more than one result.</exception>
    Task<T> QuerySingleAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a non-query command and returns the number of affected rows.
    /// </summary>
    /// <param name="sql">The SQL command to execute.</param>
    /// <param name="param">Optional parameters for the command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of affected rows.</returns>
    Task<int> ExecuteAsync(string sql, object? param = null, CancellationToken cancellationToken = default);
}
