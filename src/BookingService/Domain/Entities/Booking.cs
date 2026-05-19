namespace BookingService.Domain.Entities;

public enum BookingStatus
{
    Active,
    Returned,
    Overdue,
    Cancelled
}

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BookId { get; set; }
    public Guid UserId { get; set; }
    public string BookTitle { get; set; } = string.Empty; // denormalized for display
    public string UserName { get; set; } = string.Empty;
    public DateTime ReservedAt { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Active;
}
