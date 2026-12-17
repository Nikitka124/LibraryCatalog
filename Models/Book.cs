using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryCatalog.Models;

// Основна сутність «Книга» (сторона «багато»)
public class Book
{
    public int Id { get; set; }

    [Display(Name = "Назва")]
    [Required(ErrorMessage = "Вкажіть назву книги.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Назва – від {2} до {1} символів.")]
    public string Title { get; set; } = "";

    // Зовнішній ключ і навігаційна властивість: автор обирається зі списку
    [Display(Name = "Автор")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть автора.")]
    public int AuthorId { get; set; }

    [Display(Name = "Автор")]
    public Author? Author { get; set; }

    [Display(Name = "Рік видання")]
    [Required(ErrorMessage = "Вкажіть рік видання.")]
    [Range(1450, 2100, ErrorMessage = "Рік видання – від {1} до {2}.")]
    [NotInFutureYear]
    public int Year { get; set; } = DateTime.Today.Year;

    [Display(Name = "ISBN")]
    [Required(ErrorMessage = "Вкажіть ISBN.")]
    [StringLength(20, ErrorMessage = "ISBN – не більше {1} символів.")]
    [Isbn13]
    public string Isbn { get; set; } = "";

    [Display(Name = "Жанр")]
    [Required(ErrorMessage = "Оберіть жанр.")]
    [StringLength(40, ErrorMessage = "Жанр – не більше {1} символів.")]
    public string Genre { get; set; } = "Роман";

    // Перевірка варіанта: Copies >= 0
    [Display(Name = "Кількість примірників")]
    [Required(ErrorMessage = "Вкажіть кількість примірників.")]
    [Range(0, 1000, ErrorMessage = "Кількість примірників – від {1} до {2}.")]
    public int Copies { get; set; } = 1;

    [Display(Name = "Анотація")]
    [StringLength(1000, ErrorMessage = "Анотація – не більше {1} символів.")]
    public string? Description { get; set; }

    // Маркер паралельності (rowversion) – оптимістичне блокування
    [Timestamp]
    public byte[]? RowVersion { get; set; }

    // Правило варіанта: Copies = 0 – значок «Немає в наявності» (не зберігається в БД)
    [NotMapped]
    public bool IsOutOfStock => Copies == 0;

    [NotMapped]
    [Display(Name = "Автор")]
    public string AuthorName => Author?.Name ?? "";

    // ISBN у зручному вигляді: 9789660310001 -> 978-966-031000-1
    [NotMapped]
    public string IsbnDisplay => Isbn13Attribute.Format(Isbn);

    public static readonly string[] Genres =
    {
        "Роман", "Повість", "Новела", "Поезія", "Поема", "Драма", "Роман у віршах", "Казка", "Публіцистика"
    };
}
