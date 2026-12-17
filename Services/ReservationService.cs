using LibraryCatalog.Data;
using LibraryCatalog.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LibraryCatalog.Services;

// Додаткова функція варіанта 1: бронювання книг
public class ReservationService : IReservationService
{
    private readonly AppDbContext _db;
    private readonly LibraryOptions _options;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(AppDbContext db, IOptions<LibraryOptions> options, ILogger<ReservationService> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    // Правила перевіряються на сервері (не лише прихованням кнопки на сторінці):
    // 1) книга існує; 2) користувач ще не бронював її; 3) не перевищено ліміт активних бронювань;
    // 4) є вільний примірник (примірники мінус активні бронювання інших читачів).
    public async Task<ReserveResult> ReserveAsync(int bookId, string userId, string email, string? comment)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null) return ReserveResult.BookNotFound;
        if (await _db.Reservations.AnyAsync(r => r.BookId == bookId && r.UserId == userId && r.Status == ReservationStatus.Active))
            return ReserveResult.Duplicate;
        int active = await _db.Reservations.CountAsync(r => r.UserId == userId && r.Status == ReservationStatus.Active);
        if (active >= _options.MaxActiveReservationsPerUser) return ReserveResult.TooMany;
        int reserved = await _db.Reservations.CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.Active);
        if (book.Copies - reserved <= 0)
        {
            _logger.LogWarning("Відхилено бронювання книги {Id} «{Title}»: вільних примірників немає ({Copies} прим., {Reserved} броней)",
                bookId, book.Title, book.Copies, reserved);
            return ReserveResult.NoFreeCopies;
        }

        var reservation = new Reservation
        {
            BookId = bookId,
            UserId = userId,
            UserEmail = email,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            CreatedAt = DateTime.Now,
            HoldUntil = DateTime.Today.AddDays(_options.HoldDays),
            Status = ReservationStatus.Active
        };
        _db.Reservations.Add(reservation);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)                       // унікальний індекс (UserId, BookId) – подвійне натискання
        {
            _logger.LogWarning(ex, "Повторне бронювання книги {BookId} користувачем {Email}", bookId, email);
            return ReserveResult.Duplicate;
        }
        _logger.LogInformation("Бронювання {Id}: «{Title}» для {Email} до {Until:dd.MM.yyyy}",
            reservation.Id, book.Title, email, reservation.HoldUntil);
        return ReserveResult.Ok;
    }

    public Task<Reservation?> GetUserActiveAsync(int bookId, string userId) =>
        _db.Reservations.AsNoTracking()
            .FirstOrDefaultAsync(r => r.BookId == bookId && r.UserId == userId && r.Status == ReservationStatus.Active);

    public Task<int> CountActiveForBookAsync(int bookId) =>
        _db.Reservations.CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.Active);

    public Task<List<Reservation>> GetForUserAsync(string userId) =>
        _db.Reservations.AsNoTracking()
            .Include(r => r.Book).ThenInclude(b => b!.Author)
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.Status).ThenByDescending(r => r.CreatedAt)
            .ToListAsync();

    public Task<List<Reservation>> GetAllAsync(ReservationStatus? status)
    {
        IQueryable<Reservation> q = _db.Reservations.AsNoTracking().Include(r => r.Book).ThenInclude(b => b!.Author);
        if (status.HasValue) q = q.Where(r => r.Status == status.Value);
        return q.OrderBy(r => r.Status).ThenBy(r => r.HoldUntil).ThenBy(r => r.CreatedAt).ToListAsync();
    }

    // Скасувати можна лише власне бронювання, якщо книгу ще не видано
    public async Task<CancelResult> CancelAsync(int id, string userId)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (r == null) return CancelResult.NotFound;                   // чуже або неіснуюче – однаково «не знайдено»
        return await RemoveAsync(r, r.UserEmail);
    }

    // Адміністратор знімає бронювання, термін якого минув (читач не прийшов)
    public async Task<CancelResult> CancelByAdminAsync(int id)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return CancelResult.NotFound;
        return await RemoveAsync(r, "адміністратор");
    }

    private async Task<CancelResult> RemoveAsync(Reservation r, string who)
    {
        if (r.Status == ReservationStatus.Issued) return CancelResult.AlreadyIssued;
        _db.Reservations.Remove(r);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Скасовано бронювання {Id} книги {BookId} ({Who})", r.Id, r.BookId, who);
        return CancelResult.Ok;
    }

    // Читач прийшов – адміністратор видає заброньовану книгу: примірників на полиці стає на 1 менше
    public async Task<IssueResult> IssueAsync(int id, string adminEmail)
    {
        var r = await _db.Reservations.Include(x => x.Book).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null || r.Book == null) return IssueResult.NotFound;
        if (r.Status == ReservationStatus.Issued) return IssueResult.AlreadyIssued;
        if (r.Book.Copies == 0) return IssueResult.NoCopies;

        r.Book.Copies -= 1;
        r.Status = ReservationStatus.Issued;
        r.IssuedAt = DateTime.Now;
        r.IssuedBy = adminEmail;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Видано за бронюванням {Id}: «{Title}» для {Email}, на полиці {Copies}",
            id, r.Book.Title, r.UserEmail, r.Book.Copies);
        return IssueResult.Ok;
    }
}
