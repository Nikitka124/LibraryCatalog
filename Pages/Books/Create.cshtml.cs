using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryCatalog.Pages.Books;

public class CreateModel : PageModel
{
    internal const string DuplicateIsbn = "Книга з таким ISBN уже є в каталозі.";

    private readonly IBookService _books;
    private readonly IAuthorService _authors;

    public CreateModel(IBookService books, IAuthorService authors)
    {
        _books = books;
        _authors = authors;
    }

    [BindProperty]
    public Book Book { get; set; } = new();

    public async Task OnGetAsync(int? authorId)
    {
        if (authorId is > 0) Book.AuthorId = authorId.Value;      // перехід зі сторінки автора
        await LoadAuthorsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid && await _books.IsbnExistsAsync(Book.Isbn))
            ModelState.AddModelError("Book.Isbn", DuplicateIsbn);
        if (!ModelState.IsValid)
        {
            await LoadAuthorsAsync();
            return Page();
        }
        if (await _books.CreateAsync(Book) == SaveResult.Duplicate)
        {
            ModelState.AddModelError("Book.Isbn", DuplicateIsbn);
            await LoadAuthorsAsync();
            return Page();
        }
        TempData["Message"] = $"Книгу «{Book.Title}» додано до каталогу.";
        return RedirectToPage("Details", new { id = Book.Id });
    }

    private async Task LoadAuthorsAsync() =>
        ViewData["Authors"] = new SelectList(await _authors.GetLookupAsync(), "Id", "Name");
}
