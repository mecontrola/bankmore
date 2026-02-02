using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace BankMore.Services.Fee.Infrastructure.Persistence;

/// <summary>
/// Dapper-based read database context.
/// </summary>
public class DapperReadDbContext : IReadDbContext
{
    private readonly string _connectionString;

    public DapperReadDbContext(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("FeeDb")
            ?? "Data Source=fee.db";
    }

    public IDbConnection CreateConnection()
    {
        return new SqliteConnection(_connectionString);
    }
}
