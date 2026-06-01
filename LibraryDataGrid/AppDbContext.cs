// ============================================================
// AppDbContext.cs  –  Подключение к SQL Server через EF Core
// ============================================================
// Чтобы использовать:
//  1. Раскомментируйте пакеты EF в BooksApp.csproj
//  2. Замените строку подключения ниже
//  3. В MainWindow.xaml.cs замените LoadData() на:
//        using var ctx = new AppDbContext();
//        _allBooks = ctx.Books.Include(b => b.Genre).ToList();
// ============================================================

// using Microsoft.EntityFrameworkCore;
//
// namespace BooksApp;
//
// public class AppDbContext : DbContext
// {
//     public DbSet<MainWindow.Book>  Books  { get; set; }
//     public DbSet<MainWindow.Genre> Genres { get; set; }
//
//     protected override void OnConfiguring(DbContextOptionsBuilder options)
//         => options.UseSqlServer(
//             @"Server=.\SQLEXPRESS;Database=TEST1;Trusted_Connection=True;TrustServerCertificate=True");
// }
