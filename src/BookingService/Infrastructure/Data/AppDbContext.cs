using BookingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Booking>(e =>
        {
            e.HasKey(b => b.Id);
            e.HasIndex(b => b.UserId);
            e.HasIndex(b => b.BookId);
            e.Property(b => b.BookTitle).HasMaxLength(300);
            e.Property(b => b.UserName).HasMaxLength(100);
            e.Property(b => b.Status).HasConversion<string>();
        });
    }
}
