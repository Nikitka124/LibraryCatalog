using LibraryCatalog.Models;

namespace LibraryCatalog.Services;

public interface IReservationService
{
    Task<ReserveResult> ReserveAsync(int bookId, string userId, string email, string? comment);
    Task<Reservation?> GetUserActiveAsync(int bookId, string userId);
    Task<int> CountActiveForBookAsync(int bookId);
    Task<List<Reservation>> GetForUserAsync(string userId);
    Task<List<Reservation>> GetAllAsync(ReservationStatus? status);
    Task<CancelResult> CancelAsync(int id, string userId);
    Task<CancelResult> CancelByAdminAsync(int id);
    Task<IssueResult> IssueAsync(int id, string adminEmail);
}
