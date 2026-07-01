using System;

namespace LibraryValsoft.Data;

public class BookCopy
{
    public int Id { get; set; }

    public int BookId { get; set; }

    public Book Book { get; set; } = default!;

    public string? ConditionNote { get; set; }

    public string? InternalNote { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<BookLoan> Loans { get; set; } = new List<BookLoan>();
}
