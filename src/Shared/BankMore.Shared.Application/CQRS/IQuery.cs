namespace BankMore.Shared.Application.CQRS;

/// <summary>
/// Marker interface for queries (read operations).
/// Queries represent requests for data without modifying system state.
/// </summary>
/// <typeparam name="TResult">The type of result returned by the query.</typeparam>
public interface IQuery<TResult> { }
