using LibraryCatalog.Models;

namespace LibraryCatalog.Services;

public interface IAuthorService
{
    Task<List<AuthorRow>> GetAllWithCountsAsync(string? search = null);
    Task<List<Author>> GetLookupAsync();
    Task<Author?> GetByIdAsync(int id, bool withBooks = false);
    Task<Author?> FindByNameAsync(string name);
    Task<bool> NameExistsAsync(string name, int exceptId = 0);
    Task<SaveResult> CreateAsync(Author author);
    Task<SaveResult> UpdateAsync(Author author);
    Task<AuthorDeleteResult> DeleteAsync(int id);
}
