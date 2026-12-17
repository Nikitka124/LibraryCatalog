using LibraryCatalog.Models;

namespace LibraryCatalog.Services;

public interface IBookService
{
    Task<PaginatedList<Book>> GetPageAsync(BookQuery query);
    Task<List<Book>> GetFilteredAsync(BookQuery query);
    Task<Book?> GetByIdAsync(int id, bool withAuthor = true);
    Task<List<Book>> GetByYearAsync(int year);
    Task<List<int>> GetYearsAsync();
    Task<List<Book>> GetNewestAsync(int count);
    Task<LibraryStats> GetStatsAsync();
    Task<int> GetFreeCopiesAsync(int id);
    Task<bool> IsbnExistsAsync(string isbn, int exceptId = 0);
    Task<SaveResult> CreateAsync(Book book);
    Task<SaveResult> UpdateAsync(Book book, byte[]? originalRowVersion);
    Task<SaveResult> DeleteAsync(int id, byte[]? originalRowVersion);
    Task<SaveResult> SetCopiesAsync(int id, int copies);
    Task<(TakeResult Result, int CopiesLeft)> TakeAsync(int id);
}
