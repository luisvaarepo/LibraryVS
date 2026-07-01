using System;

namespace LibraryValsoft.Data;

/// <summary>
/// Represents one checkout transaction for a specific physical copy of a book.
/// </summary>
public class BookLoan
{
    /// <summary>
    /// Unique numeric identifier for the loan.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Identifier of the book title being loaned.
    /// </summary>
    public int BookId { get; set; }

    /// <summary>
    /// Navigation reference to the book title.
    /// </summary>
    public Book Book { get; set; } = default!;

    /// <summary>
    /// Identifier of the specific physical copy being loaned.
    /// </summary>
    public int BookCopyId { get; set; }

    /// <summary>
    /// Navigation reference to the physical copy.
    /// </summary>
    public BookCopy BookCopy { get; set; } = default!;

    /// <summary>
    /// User ID of the patron who borrowed the copy.
    /// </summary>
    public string PatronId { get; set; } = string.Empty;

    /// <summary>
    /// Navigation reference to the borrowing patron.
    /// </summary>
    public ApplicationUser Patron { get; set; } = default!;

    /// <summary>
    /// User ID of the account that processed checkout.
    /// </summary>
    public string CheckedOutByUserId { get; set; } = string.Empty;

    /// <summary>
    /// Navigation reference to the account that processed checkout.
    /// </summary>
    public ApplicationUser? CheckedOutByUser { get; set; }

    /// <summary>
    /// User ID of the account that processed return, if returned.
    /// </summary>
    public string? ReturnedByUserId { get; set; }

    /// <summary>
    /// Navigation reference to the account that processed return, if returned.
    /// </summary>
    public ApplicationUser? ReturnedByUser { get; set; }

    /// <summary>
    /// UTC time when the checkout happened.
    /// </summary>
    public DateTime CheckedOutAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// UTC due date, if one is assigned.
    /// </summary>
    public DateTime? DueAtUtc { get; set; }

    /// <summary>
    /// UTC return time; null means this loan is still active.
    /// </summary>
    public DateTime? ReturnedAtUtc { get; set; }
}
