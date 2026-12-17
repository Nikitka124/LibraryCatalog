using Microsoft.EntityFrameworkCore;

namespace LibraryCatalog.Models;

// Сторінка результатів: елементи поточної сторінки + відомості для навігації (день 8)
public class PaginatedList<T> : List<T>
{
    public int PageIndex { get; }
    public int TotalPages { get; }
    public int TotalCount { get; }

    public PaginatedList(List<T> items, int count, int pageIndex, int pageSize)
    {
        TotalCount = count;
        TotalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        PageIndex = pageIndex;
        AddRange(items);
    }

    public bool HasPreviousPage => PageIndex > 1;
    public bool HasNextPage => PageIndex < TotalPages;

    public static async Task<PaginatedList<T>> CreateAsync(IQueryable<T> source, int pageIndex, int pageSize)
    {
        int count = await source.CountAsync();                    // SELECT COUNT(*)
        int totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        pageIndex = Math.Clamp(pageIndex, 1, totalPages);          // захист від ?pageIndex=999
        var items = await source.Skip((pageIndex - 1) * pageSize)  // OFFSET ... ROWS
                                .Take(pageSize)                    // FETCH NEXT ... ROWS ONLY
                                .ToListAsync();
        return new PaginatedList<T>(items, count, pageIndex, pageSize);
    }
}
