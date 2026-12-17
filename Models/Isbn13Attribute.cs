using System.ComponentModel.DataAnnotations;

namespace LibraryCatalog.Models;

// Власний атрибут: ISBN-13 (префікс 978/979, 13 цифр, правильна контрольна цифра).
// Дефіси й пробіли дозволені: «978-966-03-1000-1».
[AttributeUsage(AttributeTargets.Property)]
public class Isbn13Attribute : ValidationAttribute
{
    public Isbn13Attribute() : base("Поле «{0}» має містити коректний ISBN-13 (13 цифр, починається з 978 або 979).") { }

    // Лише цифри: «978-966-03-1000-1» -> «9789660310001»
    public static string Normalize(string? value) =>
        new string((value ?? "").Where(char.IsDigit).ToArray());

    public static bool IsValidIsbn(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (value.Any(c => !char.IsDigit(c) && c != '-' && c != ' ')) return false;
        var d = Normalize(value);
        if (d.Length != 13 || !(d.StartsWith("978") || d.StartsWith("979"))) return false;
        int sum = 0;
        for (int i = 0; i < 12; i++) sum += (d[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return (10 - sum % 10) % 10 == d[12] - '0';                    // контрольна цифра
    }

    public static string Format(string? value)
    {
        var d = Normalize(value);
        return d.Length == 13 ? $"{d[..3]}-{d[3..6]}-{d[6..12]}-{d[12]}" : value ?? "";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        var s = value as string;
        if (string.IsNullOrWhiteSpace(s)) return ValidationResult.Success;    // порожнє значення перевіряє [Required]
        return IsValidIsbn(s)
            ? ValidationResult.Success
            : new ValidationResult(FormatErrorMessage(context.DisplayName), new[] { context.MemberName! });
    }
}
