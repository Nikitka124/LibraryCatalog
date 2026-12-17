namespace LibraryCatalog.Models;

// Параметри пошуку, фільтрації, сортування і пагінації каталогу книг
public class BookQuery
{
    public string? Search { get; set; }
    public int? AuthorId { get; set; }
    public string? Genre { get; set; }
    public bool AvailableOnly { get; set; }
    public int? YearFrom { get; set; }
    public string? Sort { get; set; }
    public int PageIndex { get; set; } = 1;

    // Параметри для тег-хелпера asp-all-route-data: зберігають стан під час переходів
    public Dictionary<string, string> ToRouteData(string? sort = null, int? page = null)
    {
        var d = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(Search)) d["search"] = Search;
        if (AuthorId is > 0) d["authorId"] = AuthorId.Value.ToString();
        if (!string.IsNullOrWhiteSpace(Genre)) d["genre"] = Genre;
        if (AvailableOnly) d["availableOnly"] = "true";
        if (YearFrom is > 0) d["yearFrom"] = YearFrom.Value.ToString();
        var s = sort ?? Sort;
        if (!string.IsNullOrWhiteSpace(s)) d["sort"] = s;
        if (page is > 1) d["pageIndex"] = page.Value.ToString();
        return d;
    }
}
