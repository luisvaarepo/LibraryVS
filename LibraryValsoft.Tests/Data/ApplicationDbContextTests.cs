using LibraryValsoft.Data;
using LibraryValsoft.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Tests.Data;

public class ApplicationDbContextTests
{
    [Fact]
    public async Task QueryFilters_ExcludeSoftDeletedRows_ByDefault()
    {
        await using var db = DbContextFactory.Create();

        var visibleBook = new Book { Isbn = "isbn-a", Title = "A", Author = "Author" };
        var deletedBook = new Book { Isbn = "isbn-b", Title = "B", Author = "Author", IsDeleted = true, DeletedAtUtc = DateTime.UtcNow };
        db.Books.AddRange(visibleBook, deletedBook);

        var visibleCopy = new BookCopy { Book = visibleBook };
        var deletedCopy = new BookCopy { Book = visibleBook, IsDeleted = true, DeletedAtUtc = DateTime.UtcNow };
        db.BookCopies.AddRange(visibleCopy, deletedCopy);

        db.Users.AddRange(
            new ApplicationUser { Id = "u1", UserName = "alive", NormalizedUserName = "ALIVE", Email = "alive@test.local", NormalizedEmail = "ALIVE@TEST.LOCAL" },
            new ApplicationUser { Id = "u2", UserName = "gone", NormalizedUserName = "GONE", Email = "gone@test.local", NormalizedEmail = "GONE@TEST.LOCAL", IsDeleted = true, DeletedAt = DateTime.UtcNow });

        await db.SaveChangesAsync();

        var books = await db.Books.ToListAsync();
        var copies = await db.BookCopies.ToListAsync();
        var users = await db.Users.ToListAsync();

        Assert.Single(books);
        Assert.Equal("isbn-a", books[0].Isbn);
        Assert.Single(copies);
        Assert.Equal(visibleCopy.Id, copies[0].Id);
        Assert.Single(users);
        Assert.Equal("u1", users[0].Id);
    }

    [Fact]
    public async Task IgnoreQueryFilters_IncludesSoftDeletedRows()
    {
        await using var db = DbContextFactory.Create();

        db.Books.AddRange(
            new Book { Isbn = "isbn-visible", Title = "Visible", Author = "A" },
            new Book { Isbn = "isbn-deleted", Title = "Deleted", Author = "A", IsDeleted = true, DeletedAtUtc = DateTime.UtcNow });

        await db.SaveChangesAsync();

        var books = await db.Books.IgnoreQueryFilters().OrderBy(x => x.Isbn).ToListAsync();

        Assert.Equal(2, books.Count);
        Assert.Contains(books, b => b.IsDeleted);
        Assert.Contains(books, b => !b.IsDeleted);
    }

    [Fact]
    public async Task BookSeedData_DoesNotDuplicate_WhenBooksAlreadyExist()
    {
        await using var db = DbContextFactory.Create();
        db.Books.Add(new Book { Isbn = "seed-lock", Title = "Existing", Author = "Existing" });
        await db.SaveChangesAsync();

        await BookSeedData.SeedAsync(db);

        Assert.Single(await db.Books.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task BookSeedData_AddsBooksWithCopyRange_WhenDatabaseIsEmpty()
    {
        await using var db = DbContextFactory.Create();

        await BookSeedData.SeedAsync(db);

        var books = await db.Books.Include(b => b.Copies).ToListAsync();

        Assert.NotEmpty(books);
        Assert.All(books, b =>
        {
            Assert.False(string.IsNullOrWhiteSpace(b.Isbn));
            Assert.InRange(b.Copies.Count, 1, 10);
        });
    }
}
