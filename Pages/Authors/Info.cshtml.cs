using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Authors;

// Сторінка з параметром маршруту варіанта: /Authors/Info/{name}
// Підходить повне ім'я («Леся Українка») або прізвище («Франко»)
public class InfoModel : PageModel
{
    private readonly IAuthorService _authors;

    public InfoModel(IAuthorService authors) => _authors = authors;

    public string? Name { get; private set; }
    public Author? Author { get; private set; }
    public List<Author> AllAuthors { get; private set; } = new();

    public int CopiesTotal => Author?.Books.Sum(b => b.Copies) ?? 0;
    public int OutOfStock => Author?.Books.Count(b => b.IsOutOfStock) ?? 0;

    public async Task<IActionResult> OnGetAsync(string? name)
    {
        Name = name?.Trim();
        if (string.IsNullOrEmpty(Name))
            return RedirectToPage("Index");
        Author = await _authors.FindByNameAsync(Name);
        if (Author == null)
        {
            AllAuthors = await _authors.GetLookupAsync();
            Response.StatusCode = StatusCodes.Status404NotFound;  // сторінка з підказками, але код 404
        }
        return Page();
    }
}
