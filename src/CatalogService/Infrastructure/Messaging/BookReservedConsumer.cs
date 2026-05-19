using CatalogService.Application.Interfaces;
using MassTransit;
using Shared.Events;

namespace CatalogService.Infrastructure.Messaging;

/// <summary>
/// Consumes BookReservedEvent from RabbitMQ and decrements available copies.
/// </summary>
public class BookReservedConsumer : IConsumer<BookReservedEvent>
{
    private readonly IBookService _bookService;
    private readonly ILogger<BookReservedConsumer> _logger;

    public BookReservedConsumer(IBookService bookService, ILogger<BookReservedConsumer> logger)
    {
        _bookService = bookService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<BookReservedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("Received BookReservedEvent for BookId={BookId}", evt.BookId);

        var success = await _bookService.UpdateStockAsync(evt.BookId, -1);
        if (!success)
            _logger.LogWarning("Failed to decrement stock for BookId={BookId}", evt.BookId);
    }
}

/// <summary>
/// Consumes BookReturnedEvent from RabbitMQ and increments available copies.
/// </summary>
public class BookReturnedConsumer : IConsumer<BookReturnedEvent>
{
    private readonly IBookService _bookService;
    private readonly ILogger<BookReturnedConsumer> _logger;

    public BookReturnedConsumer(IBookService bookService, ILogger<BookReturnedConsumer> logger)
    {
        _bookService = bookService;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<BookReturnedEvent> context)
    {
        var evt = context.Message;
        _logger.LogInformation("Received BookReturnedEvent for BookId={BookId}", evt.BookId);

        var success = await _bookService.UpdateStockAsync(evt.BookId, +1);
        if (!success)
            _logger.LogWarning("Failed to increment stock for BookId={BookId}", evt.BookId);
    }
}
