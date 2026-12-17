using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Reservations;

// Бронювання поточного читача (потрібен вхід: AuthorizePage "/Reservations/My")
public class MyModel : PageModel
{
    private readonly IReservationService _reservations;

    public MyModel(IReservationService reservations) => _reservations = reservations;

    public List<Reservation> Items { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.GetUserId();
        if (userId == null) return Challenge();
        Items = await _reservations.GetForUserAsync(userId);
        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var userId = User.GetUserId();
        if (userId == null) return Challenge();
        switch (await _reservations.CancelAsync(id, userId))
        {
            case CancelResult.Ok:
                TempData["Message"] = "Бронювання скасовано.";
                break;
            case CancelResult.AlreadyIssued:
                TempData["Error"] = "Книгу вже видано – бронювання скасувати не можна.";
                break;
            default:
                TempData["Error"] = "Бронювання не знайдено.";
                break;
        }
        return RedirectToPage();
    }
}
