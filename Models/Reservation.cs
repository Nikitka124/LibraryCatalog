using System.ComponentModel.DataAnnotations;

namespace LibraryCatalog.Models;

public enum ReservationStatus
{
    [Display(Name = "Заброньовано")] Active = 0,
    [Display(Name = "Видано")] Issued = 1
}

// Додаткова функція варіанта: бронювання книги користувачем
public class Reservation
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book? Book { get; set; }

    // Хто забронював – користувач Identity (Id та e-mail на момент бронювання)
    [Required, StringLength(450)]
    public string UserId { get; set; } = "";

    [Display(Name = "E-mail")]
    [StringLength(256)]
    public string UserEmail { get; set; } = "";

    [Display(Name = "Коментар")]
    [StringLength(300, ErrorMessage = "Коментар – не більше {1} символів.")]
    public string? Comment { get; set; }

    [Display(Name = "Заброньовано")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // До цієї дати книга чекає читача на абонементі
    [Display(Name = "Тримаємо до")]
    public DateTime HoldUntil { get; set; }

    [Display(Name = "Стан")]
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;

    public DateTime? IssuedAt { get; set; }
    public string? IssuedBy { get; set; }

    public bool IsExpired => Status == ReservationStatus.Active && HoldUntil.Date < DateTime.Today;
    public string StatusText => Status == ReservationStatus.Issued ? "Видано" : IsExpired ? "Термін минув" : "Заброньовано";
    public string StatusCss => Status == ReservationStatus.Issued ? "st-done" : IsExpired ? "st-late" : "st-wait";
}
