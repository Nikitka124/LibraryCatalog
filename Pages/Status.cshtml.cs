using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryCatalog.Pages;

// Сторінка кодів стану (UseStatusCodePagesWithReExecute("/Status/{0}"))
[IgnoreAntiforgeryToken]
public class StatusModel : PageModel
{
    public int Code { get; private set; }
    public string Title { get; private set; } = "";
    public string Text { get; private set; } = "";

    public void OnGet(int code) => Fill(code);
    public void OnPost(int code) => Fill(code);

    private void Fill(int code)
    {
        Code = code;
        (Title, Text) = code switch
        {
            404 => ("Сторінку не знайдено", "Запитаної сторінки або запису не існує. Перевірте адресу."),
            403 => ("Доступ заборонено", "У вас немає прав для перегляду цієї сторінки."),
            400 => ("Некоректний запит", "Сервер не зміг обробити запит."),
            _ => ("Помилка", $"Сервер повернув код стану {code}.")
        };
    }
}
