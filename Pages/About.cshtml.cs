using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages;

public class AboutModel : PageModel
{
    public string ServerTime { get; private set; } = "";

    public void OnGet()
    {
        ServerTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
    }
}
