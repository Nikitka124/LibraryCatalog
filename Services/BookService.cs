using LibraryCatalog.Data;
using LibraryCatalog.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryCatalog.Services;

public class BookService : IBookService
{
    private readonly AppDbContext _db;
    private readonly LibraryOptions _options;
    private readonly ILogger<BookService> _logger;

    public BookService(AppDbContext db, IOptions<LibraryOptions> options, ILogger<BookService> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    // Пошук + фільтри + сортування формують один IQueryable; SQL виконується лише під час матеріалізації
    private IQueryable<Book> BuildQuery(BookQuery q)
    {
        IQueryable<Book> books = _db.Books
            .AsNoTracking()                       // лише читання – без відстеження змін
            .Include(b => b.Author);              // жадібне завантаження автора (JOIN)

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim().ToLower();    // пошук без урахування регістру
            var digits = Isbn13Attribute.Normalize(s);
            bool byIsbn = digits.Length >= 4 && s.All(c => char.IsDigit(c) || c == '-' || c == ' ');
            books = byIsbn
                ? books.Where(b => b.Isbn.Contains(digits))                // пошук за ISBN (з дефісами чи без)
                : books.Where(b => b.Title.ToLower().Contains(s)
                                || b.Author!.Name.ToLower().Contains(s)
                                || b.Genre.ToLower().Contains(s));
        }
        if (q.AuthorId is > 0)
            books = books.Where(b => b.AuthorId == q.AuthorId);
        if (!string.IsNullOrWhiteSpace(q.Genre))
            books = books.Where(b => b.Genre == q.Genre);
        if (q.AvailableOnly)
            books = books.Where(b => b.Copies > 0);
        if (q.YearFrom is > 0)
            books = books.Where(b => b.Year >= q.YearFrom);

        return q.Sort switch
        {
            "title_desc" => books.OrderByDescending(b => b.Title),
            "author" => books.OrderBy(b => b.Author!.Name).ThenBy(b => b.Title),
            "author_desc" => books.OrderByDescending(b => b.Author!.Name).ThenBy(b => b.Title),
            "year" => books.OrderBy(b => b.Year).ThenBy(b => b.Title),
            "year_desc" => books.OrderByDescending(b => b.Year).ThenBy(b => b.Title),
            "copies" => books.OrderBy(b => b.Copies).ThenBy(b => b.Title),
            "copies_desc" => books.OrderByDescending(b => b.Copies).ThenBy(b => b.Title),
            _ => books.OrderBy(b => b.Title)
        };
    }

    public Task<PaginatedList<Book>> GetPageAsync(BookQuery query) =>
        PaginatedList<Book>.CreateAsync(BuildQuery(query), query.PageIndex, _options.PageSize);

    public Task<List<Book>> GetFilteredAsync(BookQuery query) => BuildQuery(query).ToListAsync();

    public Task<Book?> GetByIdAsync(int id, bool withAuthor = true)
    {
        IQueryable<Book> q = _db.Books.AsNoTracking();
        if (withAuthor) q = q.Include(b => b.Author);
        return q.FirstOrDefaultAsync(b => b.Id == id);
    }

    // Маршрут /Books/Year/{year}: книги, видані у вказаному році
    public Task<List<Book>> GetByYearAsync(int year) =>
        _db.Books.AsNoTracking().Include(b => b.Author)
            .Where(b => b.Year == year).OrderBy(b => b.Title).ToListAsync();

    public Task<List<int>> GetYearsAsync() =>
        _db.Books.Select(b => b.Year).Distinct().OrderByDescending(y => y).ToListAsync();

    public Task<List<Book>> GetNewestAsync(int count) =>
        _db.Books.AsNoTracking().Include(b => b.Author)
            .OrderByDescending(b => b.Year).ThenBy(b => b.Title).Take(count).ToListAsync();

    public async Task<LibraryStats> GetStatsAsync()
    {
        int books = await _db.Books.CountAsync();
        int authors = await _db.Authors.CountAsync();
        int copies = await _db.Books.SumAsync(b => (int?)b.Copies) ?? 0;
        int outOfStock = await _db.Books.CountAsync(b => b.Copies == 0);
        int reserved = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Active);
        return new LibraryStats(books, authors, copies, outOfStock, reserved);
    }

    // Вільні примірники = примірники на полиці мінус активні бронювання
    public async Task<int> GetFreeCopiesAsync(int id)
    {
        var copies = await _db.Books.Where(b => b.Id == id).Select(b => (int?)b.Copies).FirstOrDefaultAsync() ?? 0;
        var reserved = await _db.Reservations.CountAsync(r => r.BookId == id && r.Status == ReservationStatus.Active);
        return Math.Max(0, copies - reserved);
    }

    public async Task<bool> IsbnExistsAsync(string isbn, int exceptId = 0)
    {
        var digits = Isbn13Attribute.Normalize(isbn);
        return await _db.Books.AnyAsync(b => b.Id != exceptId && b.Isbn == digits);
    }

    public async Task<SaveResult> CreateAsync(Book book)
    {
        book.Title = NormalizeTitle(book.Title);
        book.Isbn = Isbn13Attribute.Normalize(book.Isbn);               // зберігаємо лише цифри
        book.Description = string.IsNullOrWhiteSpace(book.Description) ? null : book.Description.Trim();
        _db.Books.Add(book);
        try
        {
            await _db.SaveChangesAsync();                              // INSERT
        }
        catch (DbUpdateException ex)                                   // унікальний індекс Isbn
        {
            _logger.LogWarning(ex, "Не вдалося додати книгу «{Title}»: ISBN {Isbn} уже є", book.Title, book.Isbn);
            _db.Entry(book).State = EntityState.Detached;
            return SaveResult.Duplicate;
        }
        _logger.LogInformation("Додано книгу {Id} «{Title}» ({Copies} прим.)", book.Id, book.Title, book.Copies);
        return SaveResult.Ok;
    }

    public async Task<SaveResult> UpdateAsync(Book book, byte[]? originalRowVersion)
    {
        var entity = await _db.Books.FindAsync(book.Id);
        if (entity == null) return SaveResult.NotFound;

        // Оригінальне значення RowVersion з форми: EF Core додасть його в умову WHERE
        _db.Entry(entity).Property(e => e.RowVersion).OriginalValue = originalRowVersion;

        // Копіюємо лише дозволені поля (захист від overposting)
        entity.Title = NormalizeTitle(book.Title);
        entity.AuthorId = book.AuthorId;
        entity.Year = book.Year;
        entity.Isbn = Isbn13Attribute.Normalize(book.Isbn);
        entity.Genre = book.Genre;
        entity.Copies = book.Copies;
        entity.Description = string.IsNullOrWhiteSpace(book.Description) ? null : book.Description.Trim();
        try
        {
            await _db.SaveChangesAsync();                              // UPDATE ... WHERE Id AND RowVersion
            _logger.LogInformation("Оновлено книгу {Id} «{Title}»", entity.Id, entity.Title);
            return SaveResult.Ok;
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Конфлікт паралельних змін під час редагування книги {Id}", book.Id);
            return await _db.Books.AnyAsync(b => b.Id == book.Id) ? SaveResult.Concurrency : SaveResult.NotFound;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Не вдалося оновити книгу {Id}: дублікат ISBN", book.Id);
            return SaveResult.Duplicate;
        }
    }

    public async Task<SaveResult> DeleteAsync(int id, byte[]? originalRowVersion)
    {
        var entity = await _db.Books.FindAsync(id);
        if (entity == null) return SaveResult.NotFound;
        if (originalRowVersion != null)
            _db.Entry(entity).Property(e => e.RowVersion).OriginalValue = originalRowVersion;
        _db.Books.Remove(entity);                                      // бронювання видаляються каскадно
        try
        {
            await _db.SaveChangesAsync();                              // DELETE
            _logger.LogInformation("Видалено книгу {Id} «{Title}»", id, entity.Title);
            return SaveResult.Ok;
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Конфлікт паралельних змін під час видалення книги {Id}", id);
            return SaveResult.Concurrency;
        }
    }

    // Обробник варіанта OnPostTake: видати читачеві примірник без бронювання (Copies − 1).
    // Заброньовані примірники залишаються для тих, хто їх забронював.
    public async Task<(TakeResult Result, int CopiesLeft)> TakeAsync(int id)
    {
        var entity = await _db.Books.FindAsync(id);
        if (entity == null) return (TakeResult.NotFound, 0);
        if (entity.Copies == 0) return (TakeResult.NoCopies, 0);
        int reserved = await _db.Reservations.CountAsync(r => r.BookId == id && r.Status == ReservationStatus.Active);
        if (entity.Copies - reserved <= 0) return (TakeResult.AllReserved, entity.Copies);

        entity.Copies -= 1;                                            // RowVersion оновлюється автоматично
        await _db.SaveChangesAsync();
        _logger.LogInformation("Книга {Id} «{Title}»: видано примірник, залишилось {Copies}", id, entity.Title, entity.Copies);
        return (TakeResult.Ok, entity.Copies);
    }

    // Обробник OnPost сторінки Details: нова кількість примірників (перевірка Copies ≥ 0 виконується і тут)
    public async Task<SaveResult> SetCopiesAsync(int id, int copies)
    {
        if (copies < 0) throw new ArgumentOutOfRangeException(nameof(copies), "Кількість примірників не може бути від'ємною.");
        var entity = await _db.Books.FindAsync(id);
        if (entity == null) return SaveResult.NotFound;
        int old = entity.Copies;
        entity.Copies = copies;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Книга {Id} «{Title}»: кількість примірників {Old} -> {New}", id, entity.Title, old, copies);
        return SaveResult.Ok;
    }

    // Зайві пробіли в назві прибираються: «  Лісова   пісня » -> «Лісова пісня»
    private static string NormalizeTitle(string title) =>
        string.Join(' ', title.Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
