using CatalogService.Application.DTOs;

namespace CatalogService.Application.Interfaces;

public interface IBookService
{
    Task<IEnumerable<BookDto>> GetAllAsync(BookFilterDto filter);
    Task<BookDto?> GetByIdAsync(Guid id);
    Task<BookDto> CreateAsync(CreateBookDto dto);
    Task<BookDto?> UpdateAsync(Guid id, UpdateBookDto dto);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> UpdateStockAsync(Guid id, int delta); // +1 return, -1 reserve
}
