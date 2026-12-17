using System.ComponentModel.DataAnnotations;

namespace LibraryCatalog.Models;

// Довідникова сутність «Автор» (сторона «один»)
public class Author
{
    public int Id { get; set; }

    [Display(Name = "Ім'я автора")]
    [Required(ErrorMessage = "Вкажіть ім'я автора.")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "Ім'я автора – від {2} до {1} символів.")]
    public string Name { get; set; } = "";

    [Display(Name = "Країна")]
    [StringLength(60, ErrorMessage = "Країна – не більше {1} символів.")]
    public string? Country { get; set; }

    [Display(Name = "Рік народження")]
    [Range(1000, 2020, ErrorMessage = "Рік народження – від {1} до {2}.")]
    public int? BirthYear { get; set; }

    [Display(Name = "Коротка біографія")]
    [StringLength(600, ErrorMessage = "Біографія – не більше {1} символів.")]
    public string? Biography { get; set; }

    // Навігаційна властивість: усі книги автора
    public List<Book> Books { get; set; } = new();

    // Прізвище для коротких підписів і пошуку /Authors/Info/{name}: «Тарас Шевченко» -> «Шевченко»
    public string LastName => Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? Name;
}
