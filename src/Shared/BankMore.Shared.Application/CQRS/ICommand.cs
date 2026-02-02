namespace BankMore.Shared.Application.CQRS;

/// <summary>
/// Marker interface for commands (write operations).
/// Commands represent intentions to change the state of the system.
/// </summary>
/// <typeparam name="TResult">The type of result returned by the query.</typeparam>
public interface ICommand<TResult> { }
