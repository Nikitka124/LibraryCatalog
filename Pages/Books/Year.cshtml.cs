using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Books;

// Маршрут з обмеженням: /Books/Year/1913 (рік 1450–2100)
public class YearModel : PageModel
{
    private readonly IBookService _books;

    public YearModel(IBookService books) => _books = books;

    public int Year { get; private set; }
    public List<Book> Books { get; private set; } = new();
    public List<int> Years { get; private set; } = new();

    public async Task OnGetAsync(int year)
    {
        Year = year;
        Books = await _books.GetByYearAsync(year);
        Years = await _books.GetYearsAsync();
    }
}
