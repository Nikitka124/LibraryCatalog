using System.Globalization;
using System.Text;
using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryCatalog.Pages.Books;

public class IndexModel : PageModel
{
    private readonly IBookService _books;
    private readonly IAuthorService _authors;

    public IndexModel(IBookService books, IAuthorService authors)
    {
        _books = books;
        _authors = authors;
    }

    // Рядок запиту: ?search=&authorId=&genre=&availableOnly=true&yearFrom=&sort=&pageIndex=&view=table
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? AuthorId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Genre { get; set; }
    [BindProperty(SupportsGet = true)] public bool AvailableOnly { get; set; }
    [BindProperty(SupportsGet = true)] public int? YearFrom { get; set; }
    [BindProperty(SupportsGet = true)] public string? Sort { get; set; }
    [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public string? View { get; set; }

    public PaginatedList<Book> Books { get; private set; } = new(new(), 0, 1, 1);
    public SelectList AuthorOptions { get; private set; } = default!;
    public bool TableView => View == "table";
    public bool HasFilters => !string.IsNullOrWhiteSpace(Search) || AuthorId is > 0 || !string.IsNullOrWhiteSpace(Genre)
                              || AvailableOnly || YearFrom is > 0;

    public BookQuery Query => new()
    {
        Search = Search, AuthorId = AuthorId, Genre = Genre, AvailableOnly = AvailableOnly,
        YearFrom = YearFrom, Sort = Sort, PageIndex = PageIndex
    };

    // Наступний напрям сортування для заголовка стовпця
    public string SortFor(string column) => Sort == column ? column + "_desc" : column;
    public string SortIcon(string column) =>
        Sort == column || (column == "title" && string.IsNullOrEmpty(Sort)) ? " ▲" : Sort == column + "_desc" ? " ▼" : "";
    public bool IsSort(string column) =>
        Sort == column || Sort == column + "_desc" || (column == "title" && string.IsNullOrEmpty(Sort));

    public Dictionary<string, string> Route(string? sort = null, int? page = null, string? view = null)
    {
        var d = Query.ToRouteData(sort, page);
        if ((view ?? View) == "table") d["view"] = "table";
        return d;
    }

    public async Task OnGetAsync()
    {
        Books = await _books.GetPageAsync(Query);
        AuthorOptions = new SelectList(await _authors.GetLookupAsync(), "Id", "Name", AuthorId);
    }

    // Експорт поточної вибірки у CSV: /Books?handler=Export
    public async Task<IActionResult> OnGetExportAsync()
    {
        var list = await _books.GetFilteredAsync(Query);
        var sb = new StringBuilder();
        sb.AppendLine("Id;Назва;Автор;Рік;ISBN;Жанр;Примірників;Стан");
        foreach (var b in list)
            sb.AppendLine(string.Join(";", b.Id, Csv(b.Title), Csv(b.AuthorName), b.Year.ToString(CultureInfo.InvariantCulture),
                b.IsbnDisplay, Csv(b.Genre), b.Copies, b.IsOutOfStock ? "Немає в наявності" : "Є в наявності"));
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", "books.csv");                    // UTF-8 з BOM, розділювач «;»
    }

    // Екранування поля CSV; значення, що починаються з = + - @, не стануть формулою в Excel
    private static string Csv(string? value)
    {
        value ??= "";
        if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
        return value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
