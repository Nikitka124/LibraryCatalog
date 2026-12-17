using System.ComponentModel.DataAnnotations;
using LibraryCatalog.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages.Account;

public class RegisterModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ILogger<RegisterModel> _logger;

    public RegisterModel(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager,
        ILogger<RegisterModel> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Вкажіть email.")]
        [EmailAddress(ErrorMessage = "Некоректна адреса електронної пошти.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Вкажіть пароль.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль має містити від {2} до {1} символів.")]
        [DataType(DataType.Password)]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = "";

        [DataType(DataType.Password)]
        [Display(Name = "Підтвердження пароля")]
        [Compare(nameof(Password), ErrorMessage = "Паролі не збігаються.")]
        public string ConfirmPassword { get; set; } = "";
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };
        var result = await _userManager.CreateAsync(user, Input.Password);   // пароль зберігається лише як хеш
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, IdentitySeeder.UserRole);  // новий користувач – роль User
            await _signInManager.SignInAsync(user, isPersistent: false);
            _logger.LogInformation("Зареєстровано користувача {Email}", Input.Email);
            TempData["Message"] = "Реєстрацію завершено. Ласкаво просимо!";
            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
        }
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
        return Page();
    }
}
