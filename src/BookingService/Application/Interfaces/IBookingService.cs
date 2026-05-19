using BookingService.Application.DTOs;

namespace BookingService.Application.Interfaces;

public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(CreateBookingDto dto, Guid userId, string userName);
    Task<BookingDto> ReturnBookAsync(Guid bookingId, Guid userId);
    Task<IEnumerable<BookingDto>> GetUserBookingsAsync(Guid userId);
    Task<IEnumerable<BookingDto>> GetAllBookingsAsync(); // Admin only
    Task<BookingDto?> GetByIdAsync(Guid id);
}
