using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Pages.Books;

[Authorize(Roles = "Librarian")]
/// <summary>
/// Creates or updates catalog book metadata.
/// </summary>
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _dbContext;

    /// <summary>
    /// Creates the edit page model.
    /// </summary>
    /// <param name="dbContext">Database context used to load and save book data.</param>
    public EditModel(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public int? BookId { get; set; }

    /// <summary>
    /// Input payload for create/edit book form fields.
    /// </summary>
    public class InputModel
    {
        [Required]
        [StringLength(20)]
        public string Isbn { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Author { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Synopsis { get; set; }

        [StringLength(4000)]
        public string? Description { get; set; }

        [StringLength(150)]
        public string? Category { get; set; }

        [StringLength(150)]
        public string? Publisher { get; set; }

        [Range(0, 3000)]
        public int? PublicationYear { get; set; }

        [StringLength(80)]
        public string? Language { get; set; }

        [StringLength(100)]
        public string? ShelfLocation { get; set; }
    }

    /// <summary>
    /// Loads the edit form for an existing book or empty form for a new book.
    /// </summary>
    /// <param name="id">Optional book identifier; null means create mode.</param>
    /// <returns>The edit page or not-found response.</returns>
    public async Task<IActionResult> OnGetAsync(int? id)
    {
        BookId = id;
        if (!id.HasValue)
        {
            return Page();
        }

        var book = await _dbContext.Books.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(b => b.Id == id.Value);
        if (book == null)
        {
            return NotFound();
        }

        Input = new InputModel
        {
            Isbn = book.Isbn,
            Title = book.Title,
            Author = book.Author,
            Synopsis = book.Synopsis,
            Description = book.Description,
            Category = book.Category,
            Publisher = book.Publisher,
            PublicationYear = book.PublicationYear,
            Language = book.Language,
            ShelfLocation = book.ShelfLocation
        };

        return Page();
    }

    /// <summary>
    /// Validates and saves book changes for create or edit operations.
    /// </summary>
    /// <param name="id">Optional existing book identifier; null creates a new record.</param>
    /// <returns>A redirect to details on success, or redisplays the page on validation failures.</returns>
    public async Task<IActionResult> OnPostAsync(int? id)
    {
        BookId = id;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var now = DateTime.UtcNow;
        Book book;
        if (id.HasValue)
        {
            book = await _dbContext.Books.IgnoreQueryFilters().SingleOrDefaultAsync(b => b.Id == id.Value);
            if (book == null)
            {
                return NotFound();
            }
        }
        else
        {
            book = new Book
            {
                CreatedAtUtc = now
            };
            _dbContext.Books.Add(book);
        }

        var duplicateIsbn = await _dbContext.Books.IgnoreQueryFilters().AnyAsync(b => b.Isbn == Input.Isbn && b.Id != book.Id);
        if (duplicateIsbn)
        {
            ModelState.AddModelError(nameof(Input.Isbn), "ISBN must be unique.");
            return Page();
        }

        book.Isbn = Input.Isbn.Trim();
        book.Title = Input.Title.Trim();
        book.Author = Input.Author.Trim();
        book.Synopsis = Input.Synopsis?.Trim();
        book.Description = Input.Description?.Trim();
        book.Category = Input.Category?.Trim();
        book.Publisher = Input.Publisher?.Trim();
        book.PublicationYear = Input.PublicationYear;
        book.Language = Input.Language?.Trim();
        book.ShelfLocation = Input.ShelfLocation?.Trim();
        book.UpdatedAtUtc = now;

        await _dbContext.SaveChangesAsync();

        return RedirectToPage("/Books/Details", new { id = book.Id });
    }
}
