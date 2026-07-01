using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using LibraryValsoft.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Pages.Books;

[Authorize]
/// <summary>
/// Provides searchable catalog results with optional semantic (RAG) ranking.
/// </summary>
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IBookRagSearchService _bookRagSearchService;

    /// <summary>
    /// Creates the books index page model.
    /// </summary>
    /// <param name="dbContext">Database context used to query catalog data.</param>
    /// <param name="bookRagSearchService">Semantic ranking service used when a query is provided.</param>
    public IndexModel(ApplicationDbContext dbContext, IBookRagSearchService bookRagSearchService)
    {
        _dbContext = dbContext;
        _bookRagSearchService = bookRagSearchService;
    }

    public string? Query { get; set; }

    public string? AuthorFilter { get; set; }

    public string? CategoryFilter { get; set; }

    public bool IsLibrarian { get; set; }

    public bool UsedSemanticSearch { get; set; }

    public string? SemanticSearchWarning { get; set; }

    public List<BookSearchRow> Results { get; set; } = new();

    /// <summary>
    /// One row of search-ready book data shown in catalog results.
    /// </summary>
    public class BookSearchRow
    {
        public int Id { get; set; }
        public string Isbn { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string? Synopsis { get; set; }
        public string? Description { get; set; }
        public string? Publisher { get; set; }
        public int? PublicationYear { get; set; }
        public string? Language { get; set; }
        public string? ShelfLocation { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int CheckedOutCopies { get; set; }
    }

    /// <summary>
    /// Loads catalog results using text filters and optional semantic ranking.
    /// </summary>
    /// <param name="q">Free-text search query entered by the user.</param>
    /// <param name="author">Optional exact-match author filter.</param>
    /// <param name="category">Optional exact-match category filter.</param>
    public async Task OnGetAsync(string? q, string? author, string? category)
    {
        Query = q;
        AuthorFilter = author;
        CategoryFilter = category;
        IsLibrarian = User.IsInRole("Librarian");

        var booksQuery = IsLibrarian
            ? _dbContext.Books.IgnoreQueryFilters().AsNoTracking()
            : _dbContext.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(AuthorFilter))
        {
            var authorSearch = AuthorFilter.Trim().ToLower();
            booksQuery = booksQuery.Where(b => b.Author.ToLower() == authorSearch);
        }

        if (!string.IsNullOrWhiteSpace(CategoryFilter))
        {
            var categorySearch = CategoryFilter.Trim().ToLower();
            booksQuery = booksQuery.Where(b => b.Category != null && b.Category.ToLower() == categorySearch);
        }

        var candidates = await booksQuery
            .Select(b => new BookSearchRow
            {
                Id = b.Id,
                Isbn = b.Isbn,
                Title = b.Title,
                Author = b.Author,
                Category = b.Category,
                Synopsis = b.Synopsis,
                Description = b.Description,
                Publisher = b.Publisher,
                PublicationYear = b.PublicationYear,
                Language = b.Language,
                ShelfLocation = b.ShelfLocation,
                IsDeleted = b.IsDeleted,
                DeletedAtUtc = b.DeletedAtUtc,
                CreatedAtUtc = b.CreatedAtUtc,
                UpdatedAtUtc = b.UpdatedAtUtc,
                TotalCopies = b.Copies.Count(),
                AvailableCopies = b.Copies.Count(c => !c.Loans.Any(l => l.ReturnedAtUtc == null)),
                CheckedOutCopies = b.Copies.Count(c => c.Loans.Any(l => l.ReturnedAtUtc == null))
            })
            .Where(b => IsLibrarian || b.AvailableCopies > 0)
            .ToListAsync();

        if (string.IsNullOrWhiteSpace(Query))
        {
            Results = candidates
                .OrderBy(b => b.Title)
                .ThenBy(b => b.Author)
                .ToList();
            return;
        }

        var search = Query.Trim().ToLower();
        var textMatchedRows = candidates
            .Where(b =>
                b.Title.ToLower().Contains(search) ||
                b.Author.ToLower().Contains(search) ||
                b.Isbn.ToLower().Contains(search) ||
                (b.Category != null && b.Category.ToLower().Contains(search)) ||
                (b.Publisher != null && b.Publisher.ToLower().Contains(search)))
            .OrderBy(b => b.Title)
            .ThenBy(b => b.Author)
            .ToList();

        var semanticResult = await _bookRagSearchService.RankBooksAsync(
            Query,
            candidates.Select(c => new BookRagDocument
            {
                Id = c.Id,
                Isbn = c.Isbn,
                Title = c.Title,
                Author = c.Author,
                Synopsis = c.Synopsis,
                Description = c.Description,
                Category = c.Category,
                Publisher = c.Publisher,
                PublicationYear = c.PublicationYear,
                Language = c.Language,
                ShelfLocation = c.ShelfLocation,
                IsDeleted = c.IsDeleted,
                DeletedAtUtc = c.DeletedAtUtc,
                CreatedAtUtc = c.CreatedAtUtc,
                UpdatedAtUtc = c.UpdatedAtUtc
            }).ToList(),
            HttpContext.RequestAborted);

        UsedSemanticSearch = semanticResult.Succeeded;
        SemanticSearchWarning = semanticResult.Warning;

        var byId = candidates.ToDictionary(b => b.Id);
        var selectedIds = new List<int>();
        var seenIds = new HashSet<int>();

        foreach (var id in textMatchedRows.Select(x => x.Id))
        {
            if (seenIds.Add(id))
            {
                selectedIds.Add(id);
            }
        }

        foreach (var id in semanticResult.RankedBookIds)
        {
            if (byId.ContainsKey(id) && seenIds.Add(id))
            {
                selectedIds.Add(id);
            }
        }

        Results = selectedIds
            .Select(id => byId[id])
            .ToList();
    }
}
