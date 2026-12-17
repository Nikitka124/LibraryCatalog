using LibraryCatalog.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Authors;

public class IndexModel : PageModel
{
    private readonly IAuthorService _authors;

    public IndexModel(IAuthorService authors) => _authors = authors;

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    public List<AuthorRow> Authors { get; private set; } = new();

    public async Task OnGetAsync() => Authors = await _authors.GetAllWithCountsAsync(Search);
}
