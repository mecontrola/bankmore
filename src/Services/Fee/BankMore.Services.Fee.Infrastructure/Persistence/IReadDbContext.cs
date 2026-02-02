using System.Data;

namespace BankMore.Services.Fee.Infrastructure.Persistence;

/// <summary>
/// Interface for read database context using Dapper.
/// </summary>
public interface IReadDbContext
{
    IDbConnection CreateConnection();
}
