using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Pages.Books;

[Authorize(Roles = "Librarian")]
/// <summary>
/// Lets librarians review catalog inventory and soft-delete or restore books.
/// </summary>
public class ManageModel : PageModel
{
    private readonly ApplicationDbContext _dbContext;

    /// <summary>
    /// Creates the books management page model.
    /// </summary>
    /// <param name="dbContext">Database context used to query and update books.</param>
    public ManageModel(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public string? SearchTerm { get; set; }

    public List<BookRow> Books { get; set; } = new();

    /// <summary>
    /// Lightweight book row used in the management table.
    /// </summary>
    public class BookRow
    {
        public int Id { get; set; }
        public string Isbn { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string? Category { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int CheckedOutCopies { get; set; }
        public bool IsDeleted { get; set; }
    }

    /// <summary>
    /// Loads the management list with optional text search.
    /// </summary>
    /// <param name="q">Optional search term for title, author, ISBN, or category.</param>
    public async Task OnGetAsync(string? q)
    {
        SearchTerm = q;
        var books = _dbContext.Books.IgnoreQueryFilters().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            var search = SearchTerm.Trim();
            books = books.Where(b => b.Title.Contains(search) || b.Author.Contains(search) || b.Isbn.Contains(search) || (b.Category != null && b.Category.Contains(search)));
        }

        Books = await books
            .Select(b => new BookRow
            {
                Id = b.Id,
                Isbn = b.Isbn,
                Title = b.Title,
                Author = b.Author,
                Category = b.Category,
                TotalCopies = b.Copies.Count(),
                AvailableCopies = b.Copies.Count(c => !c.IsDeleted && !c.Loans.Any(l => l.ReturnedAtUtc == null)),
                CheckedOutCopies = b.Copies.Count(c => !c.IsDeleted && c.Loans.Any(l => l.ReturnedAtUtc == null)),
                IsDeleted = b.IsDeleted
            })
            .OrderBy(b => b.IsDeleted)
            .ThenBy(b => b.Title)
            .ToListAsync();
    }

    /// <summary>
    /// Soft-deletes or restores a book and its copies, depending on current state.
    /// </summary>
    /// <param name="id">Identifier of the book to update.</param>
    /// <returns>A redirect back to the management list or a page/not-found result.</returns>
    public async Task<IActionResult> OnPostToggleDeleteAsync(int id)
    {
        var book = await _dbContext.Books.IgnoreQueryFilters().Include(b => b.Copies).ThenInclude(c => c.Loans).SingleOrDefaultAsync(b => b.Id == id);
        if (book == null)
        {
            return NotFound();
        }

        var hasActiveLoan = book.Copies.Any(c => c.Loans.Any(l => l.ReturnedAtUtc == null));
        if (!book.IsDeleted && hasActiveLoan)
        {
            ModelState.AddModelError(string.Empty, "Return all copies before deleting the book.");
            await OnGetAsync(SearchTerm);
            return Page();
        }

        book.IsDeleted = !book.IsDeleted;
        book.DeletedAtUtc = book.IsDeleted ? DateTime.UtcNow : null;
        foreach (var copy in book.Copies)
        {
            copy.IsDeleted = book.IsDeleted;
            copy.DeletedAtUtc = book.IsDeleted ? DateTime.UtcNow : null;
        }

        await _dbContext.SaveChangesAsync();
        return RedirectToPage();
    }
}
