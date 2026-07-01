using LibraryValsoft.Data;
using LibraryValsoft.Pages.Books;
using LibraryValsoft.Services;
using LibraryValsoft.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;

namespace LibraryValsoft.Tests.Pages.Books;

public class BooksPageModelsTests
{
    [Fact]
    public async Task Index_OnGetAsync_PatronHidesUnavailableBooks_AndUsesRanking()
    {
        await using var db = DbContextFactory.Create();

        var availableBook = new Book { Isbn = "isbn-1", Title = "C# in Depth", Author = "Jon" };
        var unavailableBook = new Book { Isbn = "isbn-2", Title = "Out", Author = "A" };
        db.Books.AddRange(availableBook, unavailableBook);
        db.BookCopies.AddRange(
            new BookCopy { Book = availableBook },
            new BookCopy
            {
                Book = unavailableBook,
                Loans = new List<BookLoan> { new BookLoan { PatronId = "p-1", CheckedOutByUserId = "p-1", CheckedOutAtUtc = DateTime.UtcNow } }
            });
        await db.SaveChangesAsync();

        var rag = new FakeRagSearchService(new RagSearchResult { Succeeded = true, RankedBookIds = new List<int> { unavailableBook.Id, availableBook.Id } });
        var model = new IndexModel(db, rag);
        model.PageContext = new PageContext { HttpContext = PrincipalFactory.CreateHttpContext("patron-1", "patron", "Patron") };

        await model.OnGetAsync("depth", null, null);

        Assert.True(model.UsedSemanticSearch);
        Assert.Single(model.Results);
        Assert.Equal(availableBook.Id, model.Results[0].Id);
    }

    [Fact]
    public async Task Edit_OnPostAsync_ReturnsPage_WhenDuplicateIsbnFound()
    {
        await using var db = DbContextFactory.Create();
        db.Books.AddRange(
            new Book { Isbn = "dup", Title = "A", Author = "A" },
            new Book { Isbn = "unique", Title = "B", Author = "B" });
        await db.SaveChangesAsync();

        var existing = await db.Books.SingleAsync(b => b.Isbn == "unique");
        var model = new EditModel(db)
        {
            Input = new EditModel.InputModel
            {
                Isbn = "dup",
                Title = "Changed",
                Author = "Author"
            }
        };

        var result = await model.OnPostAsync(existing.Id);

        Assert.IsType<PageResult>(result);
        Assert.False(model.ModelState.IsValid);
        Assert.Contains(model.ModelState[nameof(EditModel.InputModel.Isbn)]!.Errors, e => e.ErrorMessage.Contains("unique", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Edit_OnPostAsync_CreatesBook_AndRedirectsOnSuccess()
    {
        await using var db = DbContextFactory.Create();
        var model = new EditModel(db)
        {
            Input = new EditModel.InputModel
            {
                Isbn = "new-isbn",
                Title = " New Title ",
                Author = " New Author "
            }
        };

        var result = await model.OnPostAsync(null);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Books/Details", redirect.PageName);

        var saved = await db.Books.SingleAsync();
        Assert.Equal("new-isbn", saved.Isbn);
        Assert.Equal("New Title", saved.Title);
        Assert.Equal("New Author", saved.Author);
    }

    [Fact]
    public async Task Manage_OnPostToggleDeleteAsync_ReturnsPage_WhenActiveLoanExists()
    {
        await using var db = DbContextFactory.Create();
        var book = new Book { Isbn = "isbn", Title = "Title", Author = "Author" };
        var copy = new BookCopy { Book = book };
        db.BookLoans.Add(new BookLoan
        {
            Book = book,
            BookCopy = copy,
            PatronId = "patron",
            CheckedOutByUserId = "librarian",
            CheckedOutAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        var model = new ManageModel(db);
        var result = await model.OnPostToggleDeleteAsync(book.Id);

        Assert.IsType<PageResult>(result);
        Assert.False(model.ModelState.IsValid);
    }

    [Fact]
    public async Task Manage_OnPostToggleDeleteAsync_TogglesBookAndCopies_WhenNoActiveLoans()
    {
        await using var db = DbContextFactory.Create();
        var book = new Book { Isbn = "isbn", Title = "Title", Author = "Author" };
        var copy = new BookCopy { Book = book };
        db.BookCopies.Add(copy);
        await db.SaveChangesAsync();

        var model = new ManageModel(db);
        var result = await model.OnPostToggleDeleteAsync(book.Id);

        Assert.IsType<RedirectToPageResult>(result);
        var saved = await db.Books.IgnoreQueryFilters().Include(b => b.Copies).SingleAsync();
        Assert.True(saved.IsDeleted);
        Assert.All(saved.Copies, c => Assert.True(c.IsDeleted));
    }

    [Fact]
    public async Task Details_OnPostCheckoutAsync_ReturnsForbid_ForLibrarian()
    {
        await using var db = DbContextFactory.Create();
        db.Books.Add(new Book { Id = 50, Isbn = "i", Title = "T", Author = "A" });
        await db.SaveChangesAsync();

        var userManager = IdentityFactory.CreateUserManager(db);
        var model = BuildDetailsModel(db, userManager, PrincipalFactory.CreateHttpContext("l-1", "librarian", "Librarian"));

        var result = await model.OnPostCheckoutAsync(50, null);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task Details_OnPostCheckoutAsync_CreatesLoan_ForPatron()
    {
        await using var db = DbContextFactory.Create();
        var book = new Book { Isbn = "i", Title = "T", Author = "A" };
        var copy = new BookCopy { Book = book };
        db.BookCopies.Add(copy);
        var patron = new ApplicationUser { Id = "p-1", UserName = "patron", NormalizedUserName = "PATRON", Email = "patron@test.local", NormalizedEmail = "PATRON@TEST.LOCAL" };
        db.Users.Add(patron);
        await db.SaveChangesAsync();

        var userManager = IdentityFactory.CreateUserManager(db);
        var model = BuildDetailsModel(db, userManager, PrincipalFactory.CreateHttpContext("p-1", "patron", "Patron"));

        var result = await model.OnPostCheckoutAsync(book.Id, copy.Id);

        Assert.IsType<RedirectToPageResult>(result);
        var loan = await db.BookLoans.SingleAsync();
        Assert.Equal(book.Id, loan.BookId);
        Assert.Equal(copy.Id, loan.BookCopyId);
        Assert.Equal("p-1", loan.PatronId);
    }

    [Fact]
    public async Task Details_OnPostReturnAsync_ReturnsForbid_WhenPatronDoesNotOwnLoan()
    {
        await using var db = DbContextFactory.Create();
        var book = new Book { Isbn = "i", Title = "T", Author = "A" };
        var copy = new BookCopy { Book = book };
        db.BookLoans.Add(new BookLoan
        {
            Book = book,
            BookCopy = copy,
            PatronId = "owner-id",
            CheckedOutByUserId = "owner-id",
            CheckedOutAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var userManager = IdentityFactory.CreateUserManager(db);
        var model = BuildDetailsModel(db, userManager, PrincipalFactory.CreateHttpContext("other-id", "other", "Patron"));
        var loanId = await db.BookLoans.Select(x => x.Id).SingleAsync();

        var result = await model.OnPostReturnAsync(book.Id, loanId);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task Details_OnPostToggleCopyDeleteAsync_BlocksDelete_WhenCopyCheckedOut()
    {
        await using var db = DbContextFactory.Create();
        var book = new Book { Isbn = "i", Title = "T", Author = "A" };
        var copy = new BookCopy { Book = book };
        db.BookLoans.Add(new BookLoan
        {
            Book = book,
            BookCopy = copy,
            PatronId = "p-1",
            CheckedOutByUserId = "p-1",
            CheckedOutAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var userManager = IdentityFactory.CreateUserManager(db);
        var model = BuildDetailsModel(db, userManager, PrincipalFactory.CreateHttpContext("l-1", "lib", "Librarian"));

        var result = await model.OnPostToggleCopyDeleteAsync(book.Id, copy.Id);

        Assert.IsType<RedirectToPageResult>(result);
        var saved = await db.BookCopies.IgnoreQueryFilters().SingleAsync();
        Assert.False(saved.IsDeleted);
    }

    private static DetailsModel BuildDetailsModel(ApplicationDbContext db, Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager, DefaultHttpContext httpContext)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["LibrarySettings:CheckoutDays"] = "21" })
            .Build();

        var model = new DetailsModel(db, userManager, config)
        {
            PageContext = new PageContext { HttpContext = httpContext }
        };

        model.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        return model;
    }

    private sealed class FakeRagSearchService : IBookRagSearchService
    {
        private readonly RagSearchResult _result;

        public FakeRagSearchService(RagSearchResult result)
        {
            _result = result;
        }

        public Task<RagSearchResult> RankBooksAsync(string query, IReadOnlyList<BookRagDocument> books, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_result);
        }
    }
}
