using LibraryCatalog.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibraryCatalog.Data;

// Контекст бази даних: каталог бібліотеки + таблиці ASP.NET Core Identity
public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);          // обов'язково: конфігурація таблиць Identity

        modelBuilder.Entity<Author>(e =>
        {
            e.HasIndex(a => a.Name).IsUnique();      // ім'я автора унікальне (маршрут /Authors/Info/{name})
            e.Ignore(a => a.LastName);
        });

        modelBuilder.Entity<Book>(e =>
        {
            e.HasOne(b => b.Author)
             .WithMany(a => a.Books)
             .HasForeignKey(b => b.AuthorId)
             .OnDelete(DeleteBehavior.Restrict);     // не видаляти автора, у якого є книги
            e.HasIndex(b => b.Isbn).IsUnique();      // ISBN унікальний (зберігається лише цифрами)
            e.HasIndex(b => b.Copies);
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            e.HasOne(r => r.Book)
             .WithMany()
             .HasForeignKey(r => r.BookId)
             .OnDelete(DeleteBehavior.Cascade);      // бронювання видаляються разом із книгою
            e.HasOne<IdentityUser>()
             .WithMany()
             .HasForeignKey(r => r.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            // Одне активне бронювання користувача на книгу (фільтрований унікальний індекс)
            e.HasIndex(r => new { r.UserId, r.BookId }).IsUnique().HasFilter("[Status] = 0");
            e.Property(r => r.Status).HasConversion<int>();
        });

        SeedData.Seed(modelBuilder);                 // початкові дані (HasData)
    }
}
