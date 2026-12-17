using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Authors;

public class EditModel : PageModel
{
    private readonly IAuthorService _authors;

    public EditModel(IAuthorService authors) => _authors = authors;

    [BindProperty]
    public Author Author { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var a = await _authors.GetByIdAsync(id);
        if (a == null) return NotFound();
        Author = a;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        Author.Id = id;
        ModelState.Remove("Author.Books");
        if (ModelState.IsValid && await _authors.NameExistsAsync(Author.Name, exceptId: id))
            ModelState.AddModelError("Author.Name", CreateModel.DuplicateName);
        if (!ModelState.IsValid) return Page();

        switch (await _authors.UpdateAsync(Author))
        {
            case SaveResult.NotFound:
                return NotFound();
            case SaveResult.Duplicate:
                ModelState.AddModelError("Author.Name", CreateModel.DuplicateName);
                return Page();
        }
        TempData["Message"] = $"Дані автора «{Author.Name}» оновлено.";
        return RedirectToPage("Info", new { name = Author.Name });
    }
}
