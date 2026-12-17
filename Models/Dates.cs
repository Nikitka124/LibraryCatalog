namespace LibraryCatalog.Models;

// Форматування дат і кількостей для сторінок
public static class Dates
{
    public static string Ua(this DateTime d) => d.ToString("dd.MM.yyyy");
    public static string UaTime(this DateTime d) => d.ToString("dd.MM.yyyy HH:mm");

    // Відмінювання: 1 примірник, 2 примірники, 5 примірників
    public static string Copies(this int n) => $"{n} {Plural(n, "примірник", "примірники", "примірників")}";
    public static string BooksWord(this int n) => $"{n} {Plural(n, "книга", "книги", "книг")}";

    public static string Plural(int n, string one, string few, string many)
    {
        int m100 = Math.Abs(n) % 100, m10 = m100 % 10;
        if (m100 is >= 11 and <= 14) return many;
        return m10 switch { 1 => one, >= 2 and <= 4 => few, _ => many };
    }
}
