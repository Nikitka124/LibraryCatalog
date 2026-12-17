using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Authors;

public class DeleteModel : PageModel
{
    private readonly IAuthorService _authors;

    public DeleteModel(IAuthorService authors) => _authors = authors;

    public Author Author { get; private set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var a = await _authors.GetByIdAsync(id, withBooks: true);
        if (a == null) return NotFound();
        Author = a;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var a = await _authors.GetByIdAsync(id);
        switch (await _authors.DeleteAsync(id))
        {
            case AuthorDeleteResult.NotFound:
                TempData["Error"] = "Автора вже видалено.";
                break;
            case AuthorDeleteResult.HasBooks:
                TempData["Error"] = $"Автора «{a!.Name}» не можна видалити: у каталозі є його книги. Спочатку видаліть або перенесіть їх.";
                return RedirectToPage("Delete", new { id });
            default:
                TempData["Message"] = $"Автора «{a!.Name}» видалено.";
                break;
        }
        return RedirectToPage("Index");
    }
}
