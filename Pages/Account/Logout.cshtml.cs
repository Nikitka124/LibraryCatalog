using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Account;

// Вихід лише методом POST (з антиforgery-токеном), щоб сторонній сайт не міг «розлогінити» користувача
public class LogoutModel : PageModel
{
    private readonly SignInManager<IdentityUser> _signInManager;
    public LogoutModel(SignInManager<IdentityUser> signInManager) => _signInManager = signInManager;

    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        await _signInManager.SignOutAsync();
        TempData["Message"] = "Ви вийшли із системи.";
        return RedirectToPage("/Index");
    }
}
