namespace System.Collections.Generic;

/// <summary>
/// One page of results plus the numbers a client needs to page through the rest.
/// Created by <c>ToPage(pageNumber, pageSize)</c>; serializes cleanly as an API response.
/// </summary>
/// <remarks>
/// Like the extension methods, this type lives in <c>System.Collections.Generic</c>, so it is in scope wherever that
/// namespace is imported. If your project also has its own <c>Page&lt;T&gt;</c> imported with a <c>using</c> (or a
/// global using), the name is ambiguous (CS0104): alias one of them
/// (<c>using ApiPage = MyApp.Paging.Page&lt;MyApp.Order&gt;;</c>) or write its fully qualified name.
/// </remarks>
/// <typeparam name="T">The item type.</typeparam>
public sealed class Page<T>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Page{T}"/> class.
    /// </summary>
    /// <param name="items">The items on this page.</param>
    /// <param name="pageNumber">The 1-based page number.</param>
    /// <param name="pageSize">The maximum number of items per page.</param>
    /// <param name="totalCount">The number of items across all pages.</param>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <c>null</c>.</exception>
    public Page(IReadOnlyList<T> items, int pageNumber, int pageSize, int totalCount)
    {
        Items = items ?? throw new ArgumentNullException(nameof(items));
        PageNumber = pageNumber;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    /// <summary>
    /// Gets the items on this page.
    /// </summary>
    public IReadOnlyList<T> Items { get; }

    /// <summary>
    /// Gets the 1-based page number.
    /// </summary>
    public int PageNumber { get; }

    /// <summary>
    /// Gets the maximum number of items per page.
    /// </summary>
    public int PageSize { get; }

    /// <summary>
    /// Gets the number of items across all pages.
    /// </summary>
    public int TotalCount { get; }

    /// <summary>
    /// Gets the number of pages; 0 when there are no items.
    /// </summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>
    /// Gets a value indicating whether a page exists before this one.
    /// </summary>
    public bool HasPrevious => PageNumber > 1 && TotalCount > 0;

    /// <summary>
    /// Gets a value indicating whether a page exists after this one.
    /// </summary>
    public bool HasNext => PageNumber < TotalPages;
}
