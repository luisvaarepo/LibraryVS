using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace LibraryValsoft.Pages.Books;

[Authorize]
/// <summary>
/// Shows a book's details and supports checkout, return, and copy management actions.
/// </summary>
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly int _checkoutDays;

    /// <summary>
    /// Creates the book details page model.
    /// </summary>
    /// <param name="dbContext">Database access used to read and update books, copies, and loans.</param>
    /// <param name="userManager">Identity manager used to identify the signed-in user.</param>
    /// <param name="configuration">Application settings used to read checkout duration.</param>
    public DetailsModel(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _checkoutDays = Math.Max(1, configuration.GetValue<int?>("LibrarySettings:CheckoutDays") ?? 21);
    }

    public bool IsLibrarian { get; set; }

    public BookDetailsViewModel? Book { get; set; }

    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>
    /// View model representing the selected book and its circulation context.
    /// </summary>
    public class BookDetailsViewModel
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
        public List<CopyViewModel> Copies { get; set; } = new();
        public List<LoanViewModel> CurrentLoans { get; set; } = new();
        public List<LoanViewModel> RecentLoans { get; set; } = new();
    }

    /// <summary>
    /// View model for one physical copy shown on the details page.
    /// </summary>
    public class CopyViewModel
    {
        public int Id { get; set; }
        public string CopySerial { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public bool IsAvailable { get; set; }
        public string? ConditionNote { get; set; }
        public string? CurrentBorrower { get; set; }
        public int? ActiveLoanId { get; set; }
        public DateTime? CheckedOutAtUtc { get; set; }
        public DateTime? DueAtUtc { get; set; }
    }

    /// <summary>
    /// View model for loan rows displayed on the details page.
    /// </summary>
    public class LoanViewModel
    {
        public int Id { get; set; }
        public int CopyId { get; set; }
        public string CopySerial { get; set; } = string.Empty;
        public string PatronName { get; set; } = string.Empty;
        public string ProcessedBy { get; set; } = string.Empty;
        public DateTime CheckedOutAtUtc { get; set; }
        public DateTime? DueAtUtc { get; set; }
        public DateTime? ReturnedAtUtc { get; set; }
    }

    /// <summary>
    /// Loads the book details page for the given book identifier.
    /// </summary>
    /// <param name="id">Identifier of the book to display.</param>
    /// <returns>The page result or not-found response when the book does not exist.</returns>
    public async Task<IActionResult> OnGetAsync(int id)
    {
        IsLibrarian = User.IsInRole("Librarian");
        var bookQuery = IsLibrarian ? _dbContext.Books.IgnoreQueryFilters() : _dbContext.Books;
        var book = await bookQuery.AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BookDetailsViewModel
            {
                Id = b.Id,
                Isbn = b.Isbn,
                Title = b.Title,
                Author = b.Author,
                Synopsis = b.Synopsis,
                Description = b.Description,
                Category = b.Category,
                Publisher = b.Publisher,
                PublicationYear = b.PublicationYear,
                Language = b.Language,
                ShelfLocation = b.ShelfLocation
            })
            .SingleOrDefaultAsync();

        if (book == null)
        {
            return NotFound();
        }

        var copiesQuery = IsLibrarian ? _dbContext.BookCopies.IgnoreQueryFilters() : _dbContext.BookCopies;
        var copies = await copiesQuery.AsNoTracking()
            .Where(c => c.BookId == id)
            .Select(c => new CopyViewModel
            {
                Id = c.Id,
                CopySerial = c.Id.ToString(),
                IsDeleted = c.IsDeleted,
                IsAvailable = !c.IsDeleted && !c.Loans.Any(l => l.ReturnedAtUtc == null),
                ConditionNote = c.ConditionNote,
                CurrentBorrower = c.Loans.Where(l => l.ReturnedAtUtc == null).Select(l => l.Patron.UserName).FirstOrDefault(),
                ActiveLoanId = c.Loans.Where(l => l.ReturnedAtUtc == null).Select(l => (int?)l.Id).FirstOrDefault(),
                CheckedOutAtUtc = c.Loans.Where(l => l.ReturnedAtUtc == null).Select(l => l.CheckedOutAtUtc).FirstOrDefault(),
                DueAtUtc = c.Loans.Where(l => l.ReturnedAtUtc == null).Select(l => l.DueAtUtc).FirstOrDefault()
            })
            .OrderBy(c => c.Id)
            .ToListAsync();

        book.Copies = copies;

        if (IsLibrarian)
        {
            book.CurrentLoans = await _dbContext.BookLoans
                .AsNoTracking()
                .Where(l => l.BookId == id && l.ReturnedAtUtc == null)
                .Select(l => new LoanViewModel
                {
                    Id = l.Id,
                    CopyId = l.BookCopyId,
                    CopySerial = l.BookCopyId.ToString(),
                    PatronName = l.Patron.UserName ?? l.Patron.Email ?? l.PatronId,
                    ProcessedBy = l.CheckedOutByUser.UserName ?? l.CheckedOutByUser.Email ?? l.CheckedOutByUserId,
                    CheckedOutAtUtc = l.CheckedOutAtUtc,
                    DueAtUtc = l.DueAtUtc,
                    ReturnedAtUtc = l.ReturnedAtUtc
                })
                .OrderBy(l => l.CopyId)
                .ToListAsync();

            book.RecentLoans = await _dbContext.BookLoans
                .AsNoTracking()
                .Where(l => l.BookId == id)
                .OrderByDescending(l => l.CheckedOutAtUtc)
                .Take(20)
                .Select(l => new LoanViewModel
                {
                    Id = l.Id,
                    CopyId = l.BookCopyId,
                    CopySerial = l.BookCopyId.ToString(),
                    PatronName = l.Patron.UserName ?? l.Patron.Email ?? l.PatronId,
                    ProcessedBy = l.CheckedOutByUser.UserName ?? l.CheckedOutByUser.Email ?? l.CheckedOutByUserId,
                    CheckedOutAtUtc = l.CheckedOutAtUtc,
                    DueAtUtc = l.DueAtUtc,
                    ReturnedAtUtc = l.ReturnedAtUtc
                })
                .ToListAsync();
        }

        Book = book;
        return Page();
    }

    /// <summary>
    /// Checks out an available copy of the selected book for the current patron.
    /// </summary>
    /// <param name="id">Identifier of the book being borrowed.</param>
    /// <param name="copyId">Optional specific copy identifier; when omitted, first available copy is used.</param>
    /// <returns>A redirect back to details, or a challenge/forbid/not-found result.</returns>
    public async Task<IActionResult> OnPostCheckoutAsync(int id, int? copyId)
    {
        if (User.IsInRole("Librarian"))
        {
            return Forbid();
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var book = await _dbContext.Books.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id);
        if (book == null)
        {
            return NotFound();
        }

        var alreadyCheckedOut = await _dbContext.BookLoans
            .AnyAsync(l => l.BookId == id && l.PatronId == userId && l.ReturnedAtUtc == null);
        if (alreadyCheckedOut)
        {
            StatusMessage = "You already have an active copy of this book.";
            return RedirectToPage(new { id });
        }

        IQueryable<BookCopy> availableCopies = _dbContext.BookCopies
            .Where(c => c.BookId == id && !c.Loans.Any(l => l.ReturnedAtUtc == null));

        if (copyId.HasValue)
        {
            availableCopies = availableCopies.Where(c => c.Id == copyId.Value);
        }

        var copy = await availableCopies.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (copy == null)
        {
            StatusMessage = "No available copy could be checked out.";
            return RedirectToPage(new { id });
        }

        var loan = new BookLoan
        {
            BookId = id,
            BookCopyId = copy.Id,
            PatronId = userId,
            CheckedOutByUserId = userId,
            CheckedOutAtUtc = DateTime.UtcNow,
            DueAtUtc = DateTime.UtcNow.AddDays(_checkoutDays)
        };

        _dbContext.BookLoans.Add(loan);
        await _dbContext.SaveChangesAsync();

        StatusMessage = $"Checked out copy {copy.Id}.";
        return RedirectToPage(new { id });
    }

    /// <summary>
    /// Marks an active loan as returned.
    /// </summary>
    /// <param name="id">Identifier of the book tied to the loan.</param>
    /// <param name="loanId">Identifier of the active loan to close.</param>
    /// <returns>A redirect back to details, or a challenge/forbid/not-found result.</returns>
    public async Task<IActionResult> OnPostReturnAsync(int id, int loanId)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var isLibrarian = User.IsInRole("Librarian");
        var loan = await _dbContext.BookLoans.SingleOrDefaultAsync(l => l.Id == loanId && l.BookId == id && l.ReturnedAtUtc == null);
        if (loan == null)
        {
            return NotFound();
        }

        if (!isLibrarian && loan.PatronId != userId)
        {
            return Forbid();
        }

        loan.ReturnedAtUtc = DateTime.UtcNow;
        loan.ReturnedByUserId = userId;
        await _dbContext.SaveChangesAsync();

        StatusMessage = $"Returned copy {loan.BookCopyId}.";
        return RedirectToPage(new { id });
    }

    /// <summary>
    /// Adds a new physical copy for the selected book.
    /// </summary>
    /// <param name="id">Identifier of the book receiving the new copy.</param>
    /// <returns>A redirect back to details, or a forbid/not-found result.</returns>
    public async Task<IActionResult> OnPostAddCopyAsync(int id)
    {
        if (!User.IsInRole("Librarian"))
        {
            return Forbid();
        }

        var book = await _dbContext.Books.IgnoreQueryFilters().SingleOrDefaultAsync(b => b.Id == id);
        if (book == null)
        {
            return NotFound();
        }

        _dbContext.BookCopies.Add(new BookCopy
        {
            BookId = id,
            CreatedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();
        StatusMessage = "Added a new copy.";
        return RedirectToPage(new { id });
    }

    /// <summary>
    /// Soft-deletes or restores a copy, depending on its current state.
    /// </summary>
    /// <param name="id">Identifier of the parent book.</param>
    /// <param name="copyId">Identifier of the copy to update.</param>
    /// <returns>A redirect back to details, or a forbid/not-found result.</returns>
    public async Task<IActionResult> OnPostToggleCopyDeleteAsync(int id, int copyId)
    {
        if (!User.IsInRole("Librarian"))
        {
            return Forbid();
        }

        var copy = await _dbContext.BookCopies.IgnoreQueryFilters().SingleOrDefaultAsync(c => c.BookId == id && c.Id == copyId);
        if (copy == null)
        {
            return NotFound();
        }

        var activeLoan = await _dbContext.BookLoans.AnyAsync(l => l.BookCopyId == copyId && l.ReturnedAtUtc == null);
        if (!copy.IsDeleted && activeLoan)
        {
            StatusMessage = "You cannot soft delete a copy that is currently checked out.";
            return RedirectToPage(new { id });
        }

        copy.IsDeleted = !copy.IsDeleted;
        copy.DeletedAtUtc = copy.IsDeleted ? DateTime.UtcNow : null;
        await _dbContext.SaveChangesAsync();

        StatusMessage = copy.IsDeleted ? "Copy soft deleted." : "Copy restored.";
        return RedirectToPage(new { id });
    }
}
