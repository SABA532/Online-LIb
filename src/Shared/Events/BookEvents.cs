namespace Shared.Events;

/// <summary>Published by BookingService when a book is successfully reserved.</summary>
public record BookReservedEvent(Guid BookingId, Guid BookId, Guid UserId, DateTime ReservedAt);

/// <summary>Published by BookingService when a book is returned.</summary>
public record BookReturnedEvent(Guid BookingId, Guid BookId, Guid UserId, DateTime ReturnedAt);
