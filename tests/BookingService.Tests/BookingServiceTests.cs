using BookingService.Application.DTOs;
using BookingService.Application.Services;
using BookingService.Domain.Entities;
using BookingService.Infrastructure.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;
using Shared.Events;
using Xunit;

namespace BookingService.Tests;

public class BookingServiceTests
{
    private static AppDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static BookingAppService CreateService(AppDbContext db, IPublishEndpoint? publisher = null)
    {
        publisher ??= Mock.Of<IPublishEndpoint>();
        return new BookingAppService(db, publisher);
    }

    [Fact]
    public async Task CreateBooking_ValidRequest_ReturnsBookingDto()
    {
        var db = CreateInMemoryDb();
        var service = CreateService(db);
        var userId = Guid.NewGuid();

        var dto = new CreateBookingDto { BookId = Guid.NewGuid(), BookTitle = "Clean Code", DurationDays = 14 };
        var result = await service.CreateBookingAsync(dto, userId, "testuser");

        Assert.NotNull(result);
        Assert.Equal(dto.BookId, result.BookId);
        Assert.Equal("Active", result.Status);
        Assert.Equal(userId, result.UserId);
    }

    [Fact]
    public async Task CreateBooking_ExceedsLimit_ThrowsException()
    {
        var db = CreateInMemoryDb();
        var service = CreateService(db);
        var userId = Guid.NewGuid();

        // Add 3 active bookings
        for (int i = 0; i < 3; i++)
        {
            db.Bookings.Add(new Booking
            {
                BookId = Guid.NewGuid(),
                UserId = userId,
                BookTitle = $"Book {i}",
                DueDate = DateTime.UtcNow.AddDays(14),
                Status = BookingStatus.Active
            });
        }
        await db.SaveChangesAsync();

        var dto = new CreateBookingDto { BookId = Guid.NewGuid(), BookTitle = "New Book", DurationDays = 7 };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateBookingAsync(dto, userId, "testuser"));
    }

    [Fact]
    public async Task CreateBooking_DuplicateBook_ThrowsException()
    {
        var db = CreateInMemoryDb();
        var service = CreateService(db);
        var userId = Guid.NewGuid();
        var bookId = Guid.NewGuid();

        db.Bookings.Add(new Booking
        {
            BookId = bookId,
            UserId = userId,
            BookTitle = "1984",
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = BookingStatus.Active
        });
        await db.SaveChangesAsync();

        var dto = new CreateBookingDto { BookId = bookId, BookTitle = "1984", DurationDays = 7 };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateBookingAsync(dto, userId, "testuser"));
    }

    [Fact]
    public async Task ReturnBook_ValidBooking_UpdatesStatus()
    {
        var db = CreateInMemoryDb();
        var publisherMock = new Mock<IPublishEndpoint>();
        var service = CreateService(db, publisherMock.Object);
        var userId = Guid.NewGuid();

        var booking = new Booking
        {
            BookId = Guid.NewGuid(),
            UserId = userId,
            BookTitle = "Test Book",
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = BookingStatus.Active
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var result = await service.ReturnBookAsync(booking.Id, userId);

        Assert.Equal("Returned", result.Status);
        Assert.NotNull(result.ReturnedAt);
        publisherMock.Verify(p => p.Publish(It.IsAny<BookReturnedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReturnBook_WrongUser_ThrowsUnauthorized()
    {
        var db = CreateInMemoryDb();
        var service = CreateService(db);
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();

        var booking = new Booking
        {
            BookId = Guid.NewGuid(),
            UserId = ownerId,
            BookTitle = "Test Book",
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = BookingStatus.Active
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.ReturnBookAsync(booking.Id, otherId));
    }

    [Fact]
    public async Task ReturnBook_AlreadyReturned_ThrowsException()
    {
        var db = CreateInMemoryDb();
        var service = CreateService(db);
        var userId = Guid.NewGuid();

        var booking = new Booking
        {
            BookId = Guid.NewGuid(),
            UserId = userId,
            BookTitle = "Test Book",
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = BookingStatus.Returned,
            ReturnedAt = DateTime.UtcNow
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ReturnBookAsync(booking.Id, userId));
    }

    [Fact]
    public async Task GetUserBookings_ReturnsOnlyUserBookings()
    {
        var db = CreateInMemoryDb();
        var service = CreateService(db);
        var userId = Guid.NewGuid();
        var otherId = Guid.NewGuid();

        db.Bookings.AddRange(
            new Booking { BookId = Guid.NewGuid(), UserId = userId, BookTitle = "Book A", DueDate = DateTime.UtcNow.AddDays(7) },
            new Booking { BookId = Guid.NewGuid(), UserId = userId, BookTitle = "Book B", DueDate = DateTime.UtcNow.AddDays(7) },
            new Booking { BookId = Guid.NewGuid(), UserId = otherId, BookTitle = "Book C", DueDate = DateTime.UtcNow.AddDays(7) }
        );
        await db.SaveChangesAsync();

        var result = await service.GetUserBookingsAsync(userId);

        Assert.Equal(2, result.Count());
        Assert.All(result, b => Assert.Equal(userId, b.UserId));
    }

    [Fact]
    public async Task CreateBooking_PublishesBookReservedEvent()
    {
        var db = CreateInMemoryDb();
        var publisherMock = new Mock<IPublishEndpoint>();
        var service = CreateService(db, publisherMock.Object);
        var userId = Guid.NewGuid();

        var dto = new CreateBookingDto { BookId = Guid.NewGuid(), BookTitle = "Test", DurationDays = 7 };
        await service.CreateBookingAsync(dto, userId, "user");

        publisherMock.Verify(p => p.Publish(It.IsAny<BookReservedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
