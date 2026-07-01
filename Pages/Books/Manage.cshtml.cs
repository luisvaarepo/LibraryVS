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
public class ManageModel : PageModel
{
    private readonly ApplicationDbContext _dbContext;

    public ManageModel(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public string? SearchTerm { get; set; }

    public List<BookRow> Books { get; set; } = new();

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
