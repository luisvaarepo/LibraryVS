using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Pages.Books;

[Authorize]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public IndexModel(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public string? Query { get; set; }

    public bool IsLibrarian { get; set; }

    public List<BookSearchRow> Results { get; set; } = new();

    public class BookSearchRow
    {
        public int Id { get; set; }
        public string Isbn { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string? Category { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int CheckedOutCopies { get; set; }
    }

    public async Task OnGetAsync(string? q)
    {
        Query = q;
        IsLibrarian = User.IsInRole("Librarian");

        var books = IsLibrarian ? _dbContext.Books.IgnoreQueryFilters().AsNoTracking() : _dbContext.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(Query))
        {
            var search = Query.Trim();
            books = books.Where(b =>
                b.Title.Contains(search) ||
                b.Author.Contains(search) ||
                b.Isbn.Contains(search) ||
                (b.Category != null && b.Category.Contains(search)) ||
                (b.Publisher != null && b.Publisher.Contains(search)));
        }

        Results = await books
            .Select(b => new BookSearchRow
            {
                Id = b.Id,
                Isbn = b.Isbn,
                Title = b.Title,
                Author = b.Author,
                Category = b.Category,
                TotalCopies = b.Copies.Count(),
                AvailableCopies = b.Copies.Count(c => !c.Loans.Any(l => l.ReturnedAtUtc == null)),
                CheckedOutCopies = b.Copies.Count(c => c.Loans.Any(l => l.ReturnedAtUtc == null))
            })
            .Where(b => IsLibrarian || b.AvailableCopies > 0)
            .OrderBy(b => b.Title)
            .ThenBy(b => b.Author)
            .ToListAsync();
    }
}
