using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Authors;

public class CreateModel : PageModel
{
    internal const string DuplicateName = "Автор з таким ім'ям уже є в довіднику.";

    private readonly IAuthorService _authors;

    public CreateModel(IAuthorService authors) => _authors = authors;

    [BindProperty]
    public Author Author { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        ModelState.Remove("Author.Books");                       // список книг не надходить із форми
        if (ModelState.IsValid && await _authors.NameExistsAsync(Author.Name))
            ModelState.AddModelError("Author.Name", DuplicateName);
        if (!ModelState.IsValid) return Page();

        if (await _authors.CreateAsync(Author) == SaveResult.Duplicate)
        {
            ModelState.AddModelError("Author.Name", DuplicateName);
            return Page();
        }
        TempData["Message"] = $"Автора «{Author.Name}» додано.";
        return RedirectToPage("Index");
    }
}
