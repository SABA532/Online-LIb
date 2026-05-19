using System.ComponentModel.DataAnnotations;

namespace CatalogService.Application.DTOs;

public class BookDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Genre { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    public int PublishedYear { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class CreateBookDto
{
    [Required] public string Title { get; set; } = string.Empty;
    [Required] public string Author { get; set; } = string.Empty;
    [Required] public string Genre { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    [Range(1000, 2100)] public int PublishedYear { get; set; }
    [Range(1, 1000)] public int TotalCopies { get; set; } = 1;
    public string Description { get; set; } = string.Empty;
}

public class UpdateBookDto
{
    public string? Title { get; set; }
    public string? Author { get; set; }
    public string? Genre { get; set; }
    public string? Description { get; set; }
    [Range(1, 1000)] public int? TotalCopies { get; set; }
}

public class BookFilterDto
{
    public string? Title { get; set; }
    public string? Author { get; set; }
    public string? Genre { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public bool? AvailableOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
