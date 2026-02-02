namespace BankMore.Services.CurrentAccount.API.Application.Queries;

/// <summary>
/// Result returned from the GetTransactionsQuery containing paginated transaction history.
/// </summary>
/// <param name="Items">The list of transactions for the current page.</param>
/// <param name="TotalCount">The total number of transactions across all pages.</param>
/// <param name="Page">The current page number (1-based).</param>
/// <param name="PageSize">The number of items per page.</param>
/// <param name="TotalPages">The total number of pages.</param>
/// <remarks>
/// Requirements: 7.4 - Use Dapper for all query (read) operations for optimized performance
/// </remarks>
public record GetTransactionsResult(IReadOnlyList<TransactionItem> Items, int TotalCount, int Page, int PageSize, int TotalPages);

/// <summary>
/// Represents a single transaction item in the transaction history.
/// </summary>
/// <param name="Id">The unique transaction identifier.</param>
/// <param name="Type">The transaction type ('C' for Credit, 'D' for Debit).</param>
/// <param name="Amount">The transaction amount.</param>
/// <param name="Currency">The currency code (default: BRL).</param>
/// <param name="TransactionDate">The date and time when the transaction occurred.</param>
/// <param name="Description">The optional description of the transaction.</param>
public record TransactionItem(int Id, string Type, decimal Amount, string Currency, DateTime TransactionDate, string? Description);
