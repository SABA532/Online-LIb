using System.ComponentModel.DataAnnotations;
using BookingService.Domain.Entities;

namespace BookingService.Application.DTOs;

public class BookingDto
{
    public Guid Id { get; set; }
    public Guid BookId { get; set; }
    public Guid UserId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public DateTime ReservedAt { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class CreateBookingDto
{
    [Required] public Guid BookId { get; set; }
    [Required] public string BookTitle { get; set; } = string.Empty;
    /// <summary>Loan duration in days (1-30).</summary>
    [Range(1, 30)] public int DurationDays { get; set; } = 14;
}

public class ReturnBookDto
{
    [Required] public Guid BookingId { get; set; }
}
