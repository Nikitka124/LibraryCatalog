using LibraryCatalog.Data;
using LibraryCatalog.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryCatalog.Services;

public class AuthorService : IAuthorService
{
    private readonly AppDbContext _db;
    private readonly ILogger<AuthorService> _logger;

    public AuthorService(AppDbContext db, ILogger<AuthorService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // Проєкція: кількість книг, сума примірників, скільки книг без примірників – один SQL-запит
    public async Task<List<AuthorRow>> GetAllWithCountsAsync(string? search = null)
    {
        IQueryable<Author> q = _db.Authors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(a => a.Name.ToLower().Contains(s) || (a.Country != null && a.Country.ToLower().Contains(s)));
        }
        return await q.OrderBy(a => a.Name)
            .Select(a => new AuthorRow(a.Id, a.Name, a.Country, a.BirthYear,
                a.Books.Count,
                a.Books.Sum(b => (int?)b.Copies) ?? 0,
                a.Books.Count(b => b.Copies == 0)))
            .ToListAsync();
    }

    public Task<List<Author>> GetLookupAsync() =>
        _db.Authors.AsNoTracking().OrderBy(a => a.Name).ToListAsync();

    public Task<Author?> GetByIdAsync(int id, bool withBooks = false)
    {
        IQueryable<Author> q = _db.Authors.AsNoTracking();
        if (withBooks) q = q.Include(a => a.Books.OrderBy(b => b.Title));   // фільтроване Include з сортуванням
        return q.FirstOrDefaultAsync(a => a.Id == id);
    }

    // Маршрут /Authors/Info/{name}: повне ім'я, прізвище («Франко»), початок або частина імені.
    // Авторів небагато, тому порівнюємо в пам'яті (регістр кирилиці не залежить від сортування БД).
    public async Task<Author?> FindByNameAsync(string name)
    {
        var n = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (n.Length == 0) return null;
        var all = await _db.Authors.AsNoTracking().Include(a => a.Books).ToListAsync();
        var cmp = StringComparison.CurrentCultureIgnoreCase;
        var found = all.FirstOrDefault(a => string.Equals(a.Name, n, cmp))
                 ?? all.FirstOrDefault(a => string.Equals(a.LastName, n, cmp))
                 ?? all.FirstOrDefault(a => a.Name.StartsWith(n, cmp))
                 ?? all.FirstOrDefault(a => a.Name.Contains(n, cmp));
        if (found != null) found.Books = found.Books.OrderByDescending(b => b.Year).ToList();
        return found;
    }

    public async Task<bool> NameExistsAsync(string name, int exceptId = 0)
    {
        var n = name.Trim().ToLower();
        return await _db.Authors.AnyAsync(a => a.Id != exceptId && a.Name.ToLower() == n);
    }

    public async Task<SaveResult> CreateAsync(Author author)
    {
        author.Name = author.Name.Trim();
        _db.Authors.Add(author);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Автор «{Name}» уже існує", author.Name);
            _db.Entry(author).State = EntityState.Detached;
            return SaveResult.Duplicate;
        }
        _logger.LogInformation("Додано автора {Id} «{Name}»", author.Id, author.Name);
        return SaveResult.Ok;
    }

    public async Task<SaveResult> UpdateAsync(Author author)
    {
        var entity = await _db.Authors.FindAsync(author.Id);
        if (entity == null) return SaveResult.NotFound;
        entity.Name = author.Name.Trim();
        entity.Country = author.Country;
        entity.BirthYear = author.BirthYear;
        entity.Biography = author.Biography;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Не вдалося перейменувати автора {Id}: дублікат імені", author.Id);
            return SaveResult.Duplicate;
        }
        _logger.LogInformation("Оновлено автора {Id} «{Name}»", entity.Id, entity.Name);
        return SaveResult.Ok;
    }

    // Видалення заборонене, якщо в автора є книги (DeleteBehavior.Restrict)
    public async Task<AuthorDeleteResult> DeleteAsync(int id)
    {
        var entity = await _db.Authors.FindAsync(id);
        if (entity == null) return AuthorDeleteResult.NotFound;
        if (await _db.Books.AnyAsync(b => b.AuthorId == id)) return AuthorDeleteResult.HasBooks;
        _db.Authors.Remove(entity);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Видалено автора {Id} «{Name}»", id, entity.Name);
        return AuthorDeleteResult.Ok;
    }
}
