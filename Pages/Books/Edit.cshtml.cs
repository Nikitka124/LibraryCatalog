using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryCatalog.Pages.Books;

public class EditModel : PageModel
{
    private readonly IBookService _books;
    private readonly IAuthorService _authors;

    public EditModel(IBookService books, IAuthorService authors)
    {
        _books = books;
        _authors = authors;
    }

    [BindProperty]
    public Book Book { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var b = await _books.GetByIdAsync(id, withAuthor: false);
        if (b == null) return NotFound();
        Book = b;
        await LoadAuthorsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        Book.Id = id;                                                  // Id береться з маршруту, а не з форми
        if (ModelState.IsValid && await _books.IsbnExistsAsync(Book.Isbn, exceptId: id))
            ModelState.AddModelError("Book.Isbn", CreateModel.DuplicateIsbn);
        if (!ModelState.IsValid)
        {
            await LoadAuthorsAsync();
            return Page();
        }

        switch (await _books.UpdateAsync(Book, Book.RowVersion))
        {
            case SaveResult.NotFound:
                return NotFound();
            case SaveResult.Duplicate:
                ModelState.AddModelError("Book.Isbn", CreateModel.DuplicateIsbn);
                await LoadAuthorsAsync();
                return Page();
            case SaveResult.Concurrency:
                var current = await _books.GetByIdAsync(id, withAuthor: false);
                ModelState.Clear();
                if (current != null) Book = current;
                ModelState.AddModelError(string.Empty,
                    "Запис змінив інший користувач. Нижче показано актуальні дані – внесіть зміни повторно та збережіть.");
                await LoadAuthorsAsync();
                return Page();
        }
        TempData["Message"] = $"Дані книги «{Book.Title}» оновлено.";
        return RedirectToPage("Details", new { id });
    }

    private async Task LoadAuthorsAsync() =>
        ViewData["Authors"] = new SelectList(await _authors.GetLookupAsync(), "Id", "Name");
}
