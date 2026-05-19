using CatalogService.Application.DTOs;
using CatalogService.Application.Services;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Moq;
using StackExchange.Redis;
using Xunit;

namespace CatalogService.Tests;

public class BookServiceTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static BookService CreateService(AppDbContext db)
    {
        var redisMock = new Mock<IConnectionMultiplexer>();
        var dbMock = new Mock<IDatabase>();

        dbMock.Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
              .ReturnsAsync(RedisValue.Null);
        dbMock.Setup(d => d.StringSetAsync(It.IsAny<RedisKey>(), It.IsAny<RedisValue>(), It.IsAny<TimeSpan?>(), It.IsAny<bool>(), It.IsAny<When>(), It.IsAny<CommandFlags>()))
              .ReturnsAsync(true);
        dbMock.Setup(d => d.KeyDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
              .ReturnsAsync(true);

        redisMock.Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(dbMock.Object);

        return new BookService(db, redisMock.Object);
    }

    [Fact]
    public async Task CreateBook_ValidDto_ReturnsBookDto()
    {
        var db = CreateDb();
        var service = CreateService(db);

        var dto = new CreateBookDto
        {
            Title = "Clean Code",
            Author = "Robert C. Martin",
            Genre = "Technology",
            PublishedYear = 2008,
            TotalCopies = 3
        };

        var result = await service.CreateAsync(dto);

        Assert.NotNull(result);
        Assert.Equal("Clean Code", result.Title);
        Assert.Equal(3, result.TotalCopies);
        Assert.Equal(3, result.AvailableCopies);
    }

    [Fact]
    public async Task GetAll_FilterByGenre_ReturnsFiltered()
    {
        var db = CreateDb();
        db.Books.AddRange(
            new Book { Title = "Book A", Author = "Author", Genre = "Fiction", PublishedYear = 2000, TotalCopies = 1, AvailableCopies = 1 },
            new Book { Title = "Book B", Author = "Author", Genre = "Technology", PublishedYear = 2010, TotalCopies = 2, AvailableCopies = 2 }
        );
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.GetAllAsync(new BookFilterDto { Genre = "Fiction" });

        Assert.Single(result);
        Assert.Equal("Book A", result.First().Title);
    }

    [Fact]
    public async Task GetAll_FilterAvailableOnly_ExcludesUnavailable()
    {
        var db = CreateDb();
        db.Books.AddRange(
            new Book { Title = "Available", Author = "A", Genre = "Fiction", PublishedYear = 2000, TotalCopies = 2, AvailableCopies = 2 },
            new Book { Title = "Unavailable", Author = "B", Genre = "Fiction", PublishedYear = 2000, TotalCopies = 1, AvailableCopies = 0 }
        );
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.GetAllAsync(new BookFilterDto { AvailableOnly = true });

        Assert.Single(result);
        Assert.Equal("Available", result.First().Title);
    }

    [Fact]
    public async Task UpdateStock_Decrement_ReducesAvailableCopies()
    {
        var db = CreateDb();
        var book = new Book { Title = "Test", Author = "A", Genre = "G", PublishedYear = 2000, TotalCopies = 3, AvailableCopies = 3 };
        db.Books.Add(book);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var success = await service.UpdateStockAsync(book.Id, -1);

        Assert.True(success);
        var updated = await db.Books.FindAsync(book.Id);
        Assert.Equal(2, updated!.AvailableCopies);
    }

    [Fact]
    public async Task UpdateStock_BelowZero_ReturnsFalse()
    {
        var db = CreateDb();
        var book = new Book { Title = "Test", Author = "A", Genre = "G", PublishedYear = 2000, TotalCopies = 1, AvailableCopies = 0 };
        db.Books.Add(book);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var success = await service.UpdateStockAsync(book.Id, -1);

        Assert.False(success);
    }

    [Fact]
    public async Task DeleteBook_ExistingBook_ReturnsTrue()
    {
        var db = CreateDb();
        var book = new Book { Title = "Delete Me", Author = "A", Genre = "G", PublishedYear = 2000, TotalCopies = 1, AvailableCopies = 1 };
        db.Books.Add(book);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.DeleteAsync(book.Id);

        Assert.True(result);
        Assert.Equal(0, await db.Books.CountAsync());
    }

    [Fact]
    public async Task GetAll_FilterByYearRange_ReturnsCorrect()
    {
        var db = CreateDb();
        db.Books.AddRange(
            new Book { Title = "Old", Author = "A", Genre = "G", PublishedYear = 1950, TotalCopies = 1, AvailableCopies = 1 },
            new Book { Title = "New", Author = "B", Genre = "G", PublishedYear = 2020, TotalCopies = 1, AvailableCopies = 1 }
        );
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.GetAllAsync(new BookFilterDto { YearFrom = 2000 });

        Assert.Single(result);
        Assert.Equal("New", result.First().Title);
    }
}
