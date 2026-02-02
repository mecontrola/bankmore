namespace BankMore.Services.CurrentAccount.Infrastructure.Persistence.ReadModels;

/// <summary>
/// Generic paged result container for paginated queries.
/// </summary>
/// <typeparam name="T">The type of items in the result.</typeparam>
public class PagedResult<T>
{
  /// <summary>
  /// Gets or sets the collection of items for the current page.
  /// </summary>
  public IEnumerable<T> Items { get; set; } = [];

  /// <summary>
  /// Gets or sets the total count of items across all pages.
  /// </summary>
  public int TotalCount { get; set; }

  /// <summary>
  /// Gets or sets the current page number (1-based).
  /// </summary>
  public int Page { get; set; }

  /// <summary>
  /// Gets or sets the number of items per page.
  /// </summary>
  public int PageSize { get; set; }

  /// <summary>
  /// Gets the total number of pages.
  /// </summary>
  public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;

  /// <summary>
  /// Gets a value indicating whether there is a next page.
  /// </summary>
  public bool HasNextPage => Page < TotalPages;

  /// <summary>
  /// Gets a value indicating whether there is a previous page.
  /// </summary>
  public bool HasPreviousPage => Page > 1;

  /// <summary>
  /// Creates an empty paged result.
  /// </summary>
  /// <param name="page">The current page number.</param>
  /// <param name="pageSize">The page size.</param>
  /// <returns>An empty paged result.</returns>
  public static PagedResult<T> Empty(int page, int pageSize) => new()
  {
    Items = [],
    TotalCount = 0,
    Page = page,
    PageSize = pageSize
  };
}
