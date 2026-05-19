using BookingService.Application.DTOs;
using BookingService.Application.Interfaces;
using BookingService.Domain.Entities;
using BookingService.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Events;

namespace BookingService.Application.Services;

public class BookingAppService : IBookingService
{
    private readonly AppDbContext _db;
    private readonly IPublishEndpoint _publisher;

    public BookingAppService(AppDbContext db, IPublishEndpoint publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    public async Task<BookingDto> CreateBookingAsync(CreateBookingDto dto, Guid userId, string userName)
    {
        // Business rule: user can't have more than 3 active bookings
        var activeCount = await _db.Bookings
            .CountAsync(b => b.UserId == userId && b.Status == BookingStatus.Active);

        if (activeCount >= 3)
            throw new InvalidOperationException("You cannot have more than 3 active bookings.");

        // Business rule: user can't book the same book twice
        var alreadyBooked = await _db.Bookings
            .AnyAsync(b => b.UserId == userId && b.BookId == dto.BookId && b.Status == BookingStatus.Active);

        if (alreadyBooked)
            throw new InvalidOperationException("You already have an active booking for this book.");

        var booking = new Booking
        {
            BookId = dto.BookId,
            UserId = userId,
            BookTitle = dto.BookTitle,
            UserName = userName,
            DueDate = DateTime.UtcNow.AddDays(dto.DurationDays),
            Status = BookingStatus.Active
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        // Publish event → CatalogService will decrement stock
        await _publisher.Publish(new BookReservedEvent(booking.Id, booking.BookId, userId, booking.ReservedAt));

        return MapToDto(booking);
    }

    public async Task<BookingDto> ReturnBookAsync(Guid bookingId, Guid userId)
    {
        var booking = await _db.Bookings.FindAsync(bookingId)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (booking.UserId != userId)
            throw new UnauthorizedAccessException("You can only return your own bookings.");

        if (booking.Status != BookingStatus.Active && booking.Status != BookingStatus.Overdue)
            throw new InvalidOperationException("This booking is not active.");

        booking.Status = BookingStatus.Returned;
        booking.ReturnedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        // Publish event → CatalogService will increment stock
        await _publisher.Publish(new BookReturnedEvent(booking.Id, booking.BookId, userId, booking.ReturnedAt!.Value));

        return MapToDto(booking);
    }

    public async Task<IEnumerable<BookingDto>> GetUserBookingsAsync(Guid userId)
    {
        var bookings = await _db.Bookings
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.ReservedAt)
            .ToListAsync();

        return bookings.Select(MapToDto);
    }

    public async Task<IEnumerable<BookingDto>> GetAllBookingsAsync()
    {
        var bookings = await _db.Bookings
            .OrderByDescending(b => b.ReservedAt)
            .ToListAsync();

        return bookings.Select(MapToDto);
    }

    public async Task<BookingDto?> GetByIdAsync(Guid id)
    {
        var booking = await _db.Bookings.FindAsync(id);
        return booking is null ? null : MapToDto(booking);
    }

    private static BookingDto MapToDto(Booking b) => new()
    {
        Id = b.Id,
        BookId = b.BookId,
        UserId = b.UserId,
        BookTitle = b.BookTitle,
        UserName = b.UserName,
        ReservedAt = b.ReservedAt,
        DueDate = b.DueDate,
        ReturnedAt = b.ReturnedAt,
        Status = b.Status.ToString()
    };
}
