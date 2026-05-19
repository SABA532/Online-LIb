using CatalogService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>(e =>
        {
            e.HasKey(b => b.Id);
            e.HasIndex(b => b.ISBN);
            e.Property(b => b.Title).HasMaxLength(300).IsRequired();
            e.Property(b => b.Author).HasMaxLength(200).IsRequired();
            e.Property(b => b.Genre).HasMaxLength(100).IsRequired();
        });

        // Seed data
        modelBuilder.Entity<Book>().HasData(
            new Book { Id = Guid.Parse("10000000-0000-0000-0000-000000000001"), Title = "The Great Gatsby", Author = "F. Scott Fitzgerald", Genre = "Fiction", ISBN = "978-0743273565", PublishedYear = 1925, TotalCopies = 5, AvailableCopies = 5, Description = "A story of the fabulously wealthy Jay Gatsby." },
            new Book { Id = Guid.Parse("10000000-0000-0000-0000-000000000002"), Title = "Clean Code", Author = "Robert C. Martin", Genre = "Technology", ISBN = "978-0132350884", PublishedYear = 2008, TotalCopies = 3, AvailableCopies = 3, Description = "A handbook of agile software craftsmanship." },
            new Book { Id = Guid.Parse("10000000-0000-0000-0000-000000000003"), Title = "1984", Author = "George Orwell", Genre = "Dystopia", ISBN = "978-0451524935", PublishedYear = 1949, TotalCopies = 4, AvailableCopies = 4, Description = "A dystopian social science fiction novel." }
        );
    }
}
