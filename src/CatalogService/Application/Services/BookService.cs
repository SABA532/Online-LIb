using System.Text.Json;
using CatalogService.Application.DTOs;
using CatalogService.Application.Interfaces;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace CatalogService.Application.Services;

public class BookService : IBookService
{
    private readonly AppDbContext _db;
    private readonly IDatabase _redis;
    private const string CachePrefix = "book:";
    private const int CacheTtlSeconds = 300;

    public BookService(AppDbContext db, IConnectionMultiplexer redis)
    {
        _db = db;
        _redis = redis.GetDatabase();
    }

    public async Task<IEnumerable<BookDto>> GetAllAsync(BookFilterDto filter)
    {
        // Advanced LINQ filtering
        var query = _db.Books.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Title))
            query = query.Where(b => b.Title.ToLower().Contains(filter.Title.ToLower()));

        if (!string.IsNullOrWhiteSpace(filter.Author))
            query = query.Where(b => b.Author.ToLower().Contains(filter.Author.ToLower()));

        if (!string.IsNullOrWhiteSpace(filter.Genre))
            query = query.Where(b => b.Genre.ToLower() == filter.Genre.ToLower());

        if (filter.YearFrom.HasValue)
            query = query.Where(b => b.PublishedYear >= filter.YearFrom.Value);

        if (filter.YearTo.HasValue)
            query = query.Where(b => b.PublishedYear <= filter.YearTo.Value);

        if (filter.AvailableOnly == true)
            query = query.Where(b => b.AvailableCopies > 0);

        var books = await query
            .OrderBy(b => b.Title)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return books.Select(MapToDto);
    }

    public async Task<BookDto?> GetByIdAsync(Guid id)
    {
        // Try Redis cache first
        var cached = await _redis.StringGetAsync($"{CachePrefix}{id}");
        if (cached.HasValue)
            return JsonSerializer.Deserialize<BookDto>(cached!);

        var book = await _db.Books.FindAsync(id);
        if (book is null) return null;

        var dto = MapToDto(book);
        await _redis.StringSetAsync(
            $"{CachePrefix}{id}",
            JsonSerializer.Serialize(dto),
            TimeSpan.FromSeconds(CacheTtlSeconds));

        return dto;
    }

    public async Task<BookDto> CreateAsync(CreateBookDto dto)
    {
        var book = new Book
        {
            Title = dto.Title,
            Author = dto.Author,
            Genre = dto.Genre,
            ISBN = dto.ISBN,
            PublishedYear = dto.PublishedYear,
            TotalCopies = dto.TotalCopies,
            AvailableCopies = dto.TotalCopies,
            Description = dto.Description
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync();
        return MapToDto(book);
    }

    public async Task<BookDto?> UpdateAsync(Guid id, UpdateBookDto dto)
    {
        var book = await _db.Books.FindAsync(id);
        if (book is null) return null;

        if (dto.Title is not null) book.Title = dto.Title;
        if (dto.Author is not null) book.Author = dto.Author;
        if (dto.Genre is not null) book.Genre = dto.Genre;
        if (dto.Description is not null) book.Description = dto.Description;
        if (dto.TotalCopies.HasValue)
        {
            var diff = dto.TotalCopies.Value - book.TotalCopies;
            book.TotalCopies = dto.TotalCopies.Value;
            book.AvailableCopies = Math.Max(0, book.AvailableCopies + diff);
        }

        await _db.SaveChangesAsync();
        await _redis.KeyDeleteAsync($"{CachePrefix}{id}");
        return MapToDto(book);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book is null) return false;

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        await _redis.KeyDeleteAsync($"{CachePrefix}{id}");
        return true;
    }

    public async Task<bool> UpdateStockAsync(Guid id, int delta)
    {
        var book = await _db.Books.FindAsync(id);
        if (book is null) return false;

        var newAvailable = book.AvailableCopies + delta;
        if (newAvailable < 0 || newAvailable > book.TotalCopies) return false;

        book.AvailableCopies = newAvailable;
        await _db.SaveChangesAsync();
        await _redis.KeyDeleteAsync($"{CachePrefix}{id}");
        return true;
    }

    private static BookDto MapToDto(Book b) => new()
    {
        Id = b.Id,
        Title = b.Title,
        Author = b.Author,
        Genre = b.Genre,
        ISBN = b.ISBN,
        PublishedYear = b.PublishedYear,
        TotalCopies = b.TotalCopies,
        AvailableCopies = b.AvailableCopies,
        Description = b.Description
    };
}
