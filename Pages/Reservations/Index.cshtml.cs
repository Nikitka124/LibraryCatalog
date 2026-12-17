using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Reservations;

// Видача заброньованих книг – лише бібліотекар (AuthorizePage "/Reservations/Index", "AdminOnly")
public class IndexModel : PageModel
{
    private readonly IReservationService _reservations;

    public IndexModel(IReservationService reservations) => _reservations = reservations;

    // ?status=active | issued | all
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }

    public List<Reservation> Items { get; private set; } = new();

    public async Task OnGetAsync()
    {
        ReservationStatus? filter = Status switch
        {
            "issued" => ReservationStatus.Issued,
            "all" => null,
            _ => ReservationStatus.Active
        };
        Items = await _reservations.GetAllAsync(filter);
    }

    // Читач прийшов – видати заброньовану книгу (Copies − 1)
    public async Task<IActionResult> OnPostIssueAsync(int id)
    {
        switch (await _reservations.IssueAsync(id, User.Identity?.Name ?? ""))
        {
            case IssueResult.Ok:
                TempData["Message"] = "Книгу видано читачеві, кількість примірників зменшено на 1.";
                break;
            case IssueResult.NoCopies:
                TempData["Error"] = "Примірників немає (Copies = 0). Перевірте кількість у картці книги.";
                break;
            case IssueResult.AlreadyIssued:
                TempData["Error"] = "Цю книгу вже видано.";
                break;
            default:
                TempData["Error"] = "Бронювання не знайдено.";
                break;
        }
        return RedirectToPage(new { status = Status });
    }

    // Скасування бронювання бібліотекарем (наприклад, читач не прийшов вчасно)
    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        switch (await _reservations.CancelByAdminAsync(id))
        {
            case CancelResult.Ok:
                TempData["Message"] = "Бронювання скасовано, примірник повернуто у вільний доступ.";
                break;
            case CancelResult.AlreadyIssued:
                TempData["Error"] = "Книгу вже видано – скасувати бронювання не можна.";
                break;
            default:
                TempData["Error"] = "Бронювання не знайдено.";
                break;
        }
        return RedirectToPage(new { status = Status });
    }
}
