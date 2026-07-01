using System;

namespace LibraryValsoft.Data;

public class Book
{
    public int Id { get; set; }

    public string Isbn { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public string? Synopsis { get; set; }

    public string? Description { get; set; }

    public string? Category { get; set; }

    public string? Publisher { get; set; }

    public int? PublicationYear { get; set; }

    public string? Language { get; set; }

    public string? ShelfLocation { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<BookCopy> Copies { get; set; } = new List<BookCopy>();
}
