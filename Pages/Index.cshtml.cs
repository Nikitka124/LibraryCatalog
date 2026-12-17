using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages;

public class IndexModel : PageModel
{
    private readonly IBookService _books;
    private readonly IAuthorService _authors;

    public IndexModel(IBookService books, IAuthorService authors)
    {
        _books = books;
        _authors = authors;
    }

    public LibraryStats Stats { get; private set; } = new(0, 0, 0, 0, 0);
    public List<AuthorRow> Authors { get; private set; } = new();
    public List<Book> Newest { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Stats = await _books.GetStatsAsync();
        Authors = await _authors.GetAllWithCountsAsync();
        Newest = await _books.GetNewestAsync(4);
    }
}
