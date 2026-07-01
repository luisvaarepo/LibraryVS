using System;

namespace LibraryValsoft.Data;

public class BookLoan
{
    public int Id { get; set; }

    public int BookId { get; set; }

    public Book Book { get; set; } = default!;

    public int BookCopyId { get; set; }

    public BookCopy BookCopy { get; set; } = default!;

    public string PatronId { get; set; } = string.Empty;

    public ApplicationUser Patron { get; set; } = default!;

    public string CheckedOutByUserId { get; set; } = string.Empty;

    public ApplicationUser? CheckedOutByUser { get; set; }

    public string? ReturnedByUserId { get; set; }

    public ApplicationUser? ReturnedByUser { get; set; }

    public DateTime CheckedOutAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? DueAtUtc { get; set; }

    public DateTime? ReturnedAtUtc { get; set; }
}
