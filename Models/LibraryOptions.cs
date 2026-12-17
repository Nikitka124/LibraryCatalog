using System.ComponentModel.DataAnnotations;

namespace LibraryCatalog.Models;

// Параметри бібліотеки із секції "Library" файлу appsettings.json (шаблон Options)
public class LibraryOptions
{
    public const string SectionName = "Library";

    [Required]
    public string SiteName { get; set; } = "LibraryCatalog";

    [Range(2, 50)]
    public int PageSize { get; set; } = 8;

    [Range(1, 20)]
    public int MaxActiveReservationsPerUser { get; set; } = 3;    // скільки книг один читач може тримати заброньованими

    [Range(1, 30)]
    public int HoldDays { get; set; } = 3;                        // скільки днів книга чекає читача
}
