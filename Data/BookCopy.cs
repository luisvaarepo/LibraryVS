using System;

namespace LibraryValsoft.Data;

/// <summary>
/// Represents a single physical copy of a catalog book.
/// </summary>
public class BookCopy
{
    /// <summary>
    /// Unique numeric identifier for this copy.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Parent book identifier.
    /// </summary>
    public int BookId { get; set; }

    /// <summary>
    /// Navigation reference to the parent book.
    /// </summary>
    public Book Book { get; set; } = default!;

    /// <summary>
    /// Public condition note (for example: Good, Worn cover).
    /// </summary>
    public string? ConditionNote { get; set; }

    /// <summary>
    /// Internal staff-only note for operational details.
    /// </summary>
    public string? InternalNote { get; set; }

    /// <summary>
    /// Indicates whether this copy is soft-deleted.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// UTC time when the copy was soft-deleted, if applicable.
    /// </summary>
    public DateTime? DeletedAtUtc { get; set; }

    /// <summary>
    /// UTC creation timestamp for this copy record.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Loan history entries associated with this copy.
    /// </summary>
    public ICollection<BookLoan> Loans { get; set; } = new List<BookLoan>();
}
