using System.ComponentModel.DataAnnotations;

namespace LibraryCatalog.Models;

// Власний атрибут: рік не може бути пізнішим за поточний (книгу ще не видано)
[AttributeUsage(AttributeTargets.Property)]
public class NotInFutureYearAttribute : ValidationAttribute
{
    public NotInFutureYearAttribute() : base("Поле «{0}» не може бути пізнішим за {1} рік.") { }

    public override string FormatErrorMessage(string name) =>
        string.Format(ErrorMessageString, name, DateTime.Today.Year);

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is int year && year > DateTime.Today.Year)
            return new ValidationResult(FormatErrorMessage(context.DisplayName), new[] { context.MemberName! });
        return ValidationResult.Success;
    }
}
