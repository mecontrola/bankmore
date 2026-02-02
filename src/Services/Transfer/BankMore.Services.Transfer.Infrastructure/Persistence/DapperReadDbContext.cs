using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace BankMore.Services.Transfer.Infrastructure.Persistence;

/// <summary>
/// Dapper-based implementation of IReadDbContext for optimized read operations.
/// Uses SQLite for development (can be changed to other databases for production).
/// </summary>
/// <remarks>
/// Initializes a new instance of the DapperReadDbContext.
/// </remarks>
/// <param name="configuration">The application configuration containing the connection string.</param>
/// <exception cref="InvalidOperationException">Thrown when the connection string is not configured.</exception>
public class DapperReadDbContext(IConfiguration configuration) : IReadDbContext
{
    private readonly string _connectionString = configuration.GetConnectionString("TransferDb")
                                             ?? throw new InvalidOperationException("Connection string 'TransferDb' is not configured.");

    /// <inheritdoc />
    public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(sql, param, cancellationToken: cancellationToken);
        return await connection.QueryAsync<T>(command);
    }

    /// <inheritdoc />
    public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(sql, param, cancellationToken: cancellationToken);
        return await connection.QueryFirstOrDefaultAsync<T>(command);
    }

    /// <inheritdoc />
    public async Task<T> QuerySingleAsync<T>(string sql, object? param = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(sql, param, cancellationToken: cancellationToken);
        return await connection.QuerySingleAsync<T>(command);
    }

    /// <inheritdoc />
    public async Task<int> ExecuteAsync(string sql, object? param = null, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var command = new CommandDefinition(sql, param, cancellationToken: cancellationToken);
        return await connection.ExecuteAsync(command);
    }
}
