namespace LibraryCatalog.Services;

// Результати операцій сервісного шару: сторінка вирішує, яке повідомлення показати
public enum SaveResult { Ok, NotFound, Concurrency, Duplicate }

public enum AuthorDeleteResult { Ok, NotFound, HasBooks }

// Обробник OnPostTake: видати примірник (Copies − 1)
public enum TakeResult { Ok, NotFound, NoCopies, AllReserved }

// Бронювання: лише за наявності вільного (не заброньованого) примірника
public enum ReserveResult { Ok, BookNotFound, NoFreeCopies, Duplicate, TooMany }

public enum CancelResult { Ok, NotFound, AlreadyIssued }

public enum IssueResult { Ok, NotFound, AlreadyIssued, NoCopies }

// Рядок таблиці авторів зі статистикою (проєкція Select – лише потрібні стовпці)
public record AuthorRow(int Id, string Name, string? Country, int? BirthYear, int BookCount, int CopiesTotal, int OutOfStockCount);

// Показники для головної сторінки
public record LibraryStats(int Books, int Authors, int Copies, int OutOfStock, int ActiveReservations);
