using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Books;

public class DeleteModel : PageModel
{
    private readonly IBookService _books;
    private readonly IReservationService _reservations;

    public DeleteModel(IBookService books, IReservationService reservations)
    {
        _books = books;
        _reservations = reservations;
    }

    public Book Book { get; private set; } = default!;
    public int ReservedCount { get; private set; }

    [BindProperty]
    public byte[]? RowVersion { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var b = await _books.GetByIdAsync(id);
        if (b == null) return NotFound();
        Book = b;
        RowVersion = b.RowVersion;
        ReservedCount = await _reservations.CountActiveForBookAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var b = await _books.GetByIdAsync(id, withAuthor: false);
        if (b == null)
        {
            TempData["Error"] = "Книгу вже видалено.";
            return RedirectToPage("Index");
        }
        switch (await _books.DeleteAsync(id, RowVersion))
        {
            case SaveResult.Concurrency:
                TempData["Error"] = "Запис змінив інший користувач. Перевірте актуальні дані та повторіть видалення.";
                return RedirectToPage("Delete", new { id });
            case SaveResult.NotFound:
                TempData["Error"] = "Книгу вже видалено.";
                return RedirectToPage("Index");
        }
        TempData["Message"] = $"Книгу «{b.Title}» видалено з каталогу.";
        return RedirectToPage("Index");
    }
}
