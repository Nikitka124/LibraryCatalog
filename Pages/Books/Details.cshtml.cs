using System.ComponentModel.DataAnnotations;
using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace LibraryCatalog.Pages.Books;

// Маршрут варіанта: /Books/Details/{id}
// OnPost – зміна кількості примірників з перевіркою Copies ≥ 0;
// OnPostTake – видати примірник (Copies − 1); OnPostReserve / OnPostCancel – бронювання читачем
public class DetailsModel : PageModel
{
    private readonly IBookService _books;
    private readonly IReservationService _reservations;
    private readonly UserManager<IdentityUser> _users;
    private readonly LibraryOptions _options;

    public DetailsModel(IBookService books, IReservationService reservations, UserManager<IdentityUser> users,
        IOptions<LibraryOptions> options)
    {
        _books = books;
        _reservations = reservations;
        _users = users;
        _options = options.Value;
    }

    public Book Book { get; private set; } = default!;
    public Reservation? MyReservation { get; private set; }
    public int ReservedCount { get; private set; }
    public int FreeCopies => Math.Max(0, Book.Copies - ReservedCount);
    public int HoldDays => _options.HoldDays;
    public int MaxReservations => _options.MaxActiveReservationsPerUser;

    // Форма адміністратора «Кількість примірників» (лише це поле приходить із запиту)
    [BindProperty]
    [Display(Name = "Кількість примірників")]
    [Range(0, 1000, ErrorMessage = "Кількість примірників – від {1} до {2}.")]
    public int NewCopies { get; set; }

    // Форма бронювання
    [BindProperty]
    [Display(Name = "Коментар для бібліотекаря")]
    [StringLength(300, ErrorMessage = "Коментар – не більше {1} символів.")]
    public string? Comment { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id)) return NotFound();
        NewCopies = Book.Copies;
        return Page();
    }

    // OnPost: нова кількість примірників. Перевірка варіанта: Copies ≥ 0
    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!User.IsInRole("Admin")) return Forbid();
        ModelState.Remove(nameof(Comment));
        if (NewCopies < 0)
            ModelState.AddModelError(nameof(NewCopies), "Кількість примірників не може бути від'ємною (Copies ≥ 0).");
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id)) return NotFound();
            return Page();
        }
        if (await _books.SetCopiesAsync(id, NewCopies) == SaveResult.NotFound) return NotFound();
        TempData["Message"] = NewCopies == 0
            ? "Кількість примірників: 0. Книгу позначено «Немає в наявності»."
            : $"Кількість примірників змінено: {NewCopies.Copies()}.";
        return RedirectToPage(new { id });                         // PRG
    }

    // OnPostTake: видати один примірник (Copies − 1), лише бібліотекар
    public async Task<IActionResult> OnPostTakeAsync(int id)
    {
        if (!User.IsInRole("Admin")) return Forbid();              // захист і від підробленого POST-запиту
        var (result, left) = await _books.TakeAsync(id);
        switch (result)
        {
            case TakeResult.NotFound:
                return NotFound();
            case TakeResult.NoCopies:
                TempData["Error"] = "Примірників немає (Copies = 0) – видати книгу неможливо.";
                break;
            case TakeResult.AllReserved:
                TempData["Error"] = "Усі примірники заброньовані читачами. Видайте книгу через розділ «Видача».";
                break;
            default:
                TempData["Message"] = left == 0
                    ? "Примірник видано. Це був останній – книга тепер «Немає в наявності»."
                    : $"Примірник видано. Залишилось: {left.Copies()}.";
                break;
        }
        return RedirectToPage(new { id });
    }

    // Додаткова функція: бронювання книги користувачем
    public async Task<IActionResult> OnPostReserveAsync(int id)
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        ModelState.Remove(nameof(NewCopies));
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id)) return NotFound();
            return Page();
        }
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();

        switch (await _reservations.ReserveAsync(id, user.Id, user.Email ?? "", Comment))
        {
            case ReserveResult.BookNotFound:
                return NotFound();
            case ReserveResult.Ok:
                TempData["Message"] = $"Книгу заброньовано. Заберіть її в бібліотеці протягом {HoldDays} днів.";
                break;
            case ReserveResult.Duplicate:
                TempData["Error"] = "Ви вже забронювали цю книгу. Повторне бронювання тієї самої книги заборонене.";
                break;
            case ReserveResult.TooMany:
                TempData["Error"] = $"Можна мати не більше {MaxReservations} активних бронювань.";
                break;
            case ReserveResult.NoFreeCopies:
                TempData["Error"] = "Вільних примірників немає – забронювати книгу зараз неможливо.";
                break;
        }
        return RedirectToPage(new { id });
    }

    // Скасування власного бронювання
    public async Task<IActionResult> OnPostCancelAsync(int id, int reservationId)
    {
        var userId = User.GetUserId();
        if (userId == null) return Challenge();
        switch (await _reservations.CancelAsync(reservationId, userId))
        {
            case CancelResult.Ok:
                TempData["Message"] = "Бронювання скасовано. Примірник знову доступний іншим читачам.";
                break;
            case CancelResult.AlreadyIssued:
                TempData["Error"] = "Книгу вже видано – бронювання скасувати не можна.";
                break;
            default:
                TempData["Error"] = "Бронювання не знайдено.";
                break;
        }
        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadAsync(int id)
    {
        var book = await _books.GetByIdAsync(id);
        if (book == null) return false;
        Book = book;
        ReservedCount = await _reservations.CountActiveForBookAsync(id);
        var userId = User.GetUserId();
        if (userId != null) MyReservation = await _reservations.GetUserActiveAsync(id, userId);
        return true;
    }
}
