using System;

namespace LibraryValsoft.Data;

/// <summary>
/// Represents a catalog book record shared by one or more physical copies.
/// </summary>
public class Book
{
    /// <summary>
    /// Unique numeric identifier for this book record.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// International Standard Book Number used as a unique catalog key.
    /// </summary>
    public string Isbn { get; set; } = string.Empty;

    /// <summary>
    /// Public title shown in listings and search results.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Author name displayed in catalog pages.
    /// </summary>
    public string Author { get; set; } = string.Empty;

    /// <summary>
    /// Short summary used for quick context.
    /// </summary>
    public string? Synopsis { get; set; }

    /// <summary>
    /// Longer description used for richer search and details.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Optional category label such as Fiction or Nonfiction.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Publisher name for reference and filtering.
    /// </summary>
    public string? Publisher { get; set; }

    /// <summary>
    /// Optional publication year.
    /// </summary>
    public int? PublicationYear { get; set; }

    /// <summary>
    /// Language the book is written in.
    /// </summary>
    public string? Language { get; set; }

    /// <summary>
    /// Shelf code used by staff to locate the book physically.
    /// </summary>
    public string? ShelfLocation { get; set; }

    /// <summary>
    /// Indicates whether the book is soft-deleted from normal views.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// UTC time when the book was soft-deleted, if applicable.
    /// </summary>
    public DateTime? DeletedAtUtc { get; set; }

    /// <summary>
    /// UTC creation timestamp.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// UTC timestamp of the latest update.
    /// </summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Physical copies that belong to this book title.
    /// </summary>
    public ICollection<BookCopy> Copies { get; set; } = new List<BookCopy>();
}
