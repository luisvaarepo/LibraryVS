using LibraryValsoft.Controllers;
using LibraryValsoft.Data;
using LibraryValsoft.Models;
using LibraryValsoft.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace LibraryValsoft.Tests.Controllers;

public class HomeControllerTests
{
    [Fact]
    public async Task Index_ReturnsAnonymousModel_WhenNotAuthenticated()
    {
        await using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);
        var controller = new HomeController(db, userManager)
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity())
                }
            }
        };

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<HomeIndexViewModel>(view.Model);
        Assert.False(model.IsAuthenticated);
        Assert.False(model.IsLibrarian);
        Assert.Empty(model.Books);
        Assert.Empty(model.Loans);
    }

    [Fact]
    public async Task Index_ReturnsLibrarianDashboard_WithTotalsAndLoans()
    {
        await using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);

        var librarian = new ApplicationUser { Id = "lib-1", UserName = "lib", NormalizedUserName = "LIB", Email = "lib@test.local", NormalizedEmail = "LIB@TEST.LOCAL" };
        var patron = new ApplicationUser { Id = "pat-1", UserName = "pat", NormalizedUserName = "PAT", Email = "pat@test.local", NormalizedEmail = "PAT@TEST.LOCAL" };
        await userManager.CreateAsync(librarian, "Pass123!");
        await userManager.CreateAsync(patron, "Pass123!");

        var book = new Book { Isbn = "isbn-1", Title = "Title", Author = "Author" };
        var copy = new BookCopy { Book = book };
        db.BookLoans.Add(new BookLoan
        {
            Book = book,
            BookCopy = copy,
            PatronId = patron.Id,
            CheckedOutByUserId = librarian.Id,
            CheckedOutAtUtc = DateTime.UtcNow.AddDays(-1),
            DueAtUtc = DateTime.UtcNow.AddDays(7)
        });
        await db.SaveChangesAsync();

        var controller = new HomeController(db, userManager)
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = PrincipalFactory.CreateHttpContext(librarian.Id, librarian.UserName, "Librarian")
            }
        };

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<HomeIndexViewModel>(view.Model);

        Assert.True(model.IsAuthenticated);
        Assert.True(model.IsLibrarian);
        Assert.Equal(1, model.TotalBooks);
        Assert.Equal(1, model.TotalCopies);
        Assert.Equal(1, model.ActiveLoans);
        Assert.Single(model.Books);
        Assert.Single(model.Loans);
    }

    [Fact]
    public async Task Index_ReturnsPatronDashboard_WithOwnLoansOnly()
    {
        await using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);

        var librarian = new ApplicationUser { Id = "lib-1", UserName = "lib", NormalizedUserName = "LIB", Email = "lib@test.local", NormalizedEmail = "LIB@TEST.LOCAL" };
        var patron = new ApplicationUser { Id = "pat-1", UserName = "pat", NormalizedUserName = "PAT", Email = "pat@test.local", NormalizedEmail = "PAT@TEST.LOCAL" };
        var otherPatron = new ApplicationUser { Id = "pat-2", UserName = "other", NormalizedUserName = "OTHER", Email = "other@test.local", NormalizedEmail = "OTHER@TEST.LOCAL" };
        await userManager.CreateAsync(librarian, "Pass123!");
        await userManager.CreateAsync(patron, "Pass123!");
        await userManager.CreateAsync(otherPatron, "Pass123!");

        var visibleBook = new Book { Isbn = "isbn-visible", Title = "Visible", Author = "Author" };
        var checkedOutBook = new Book { Isbn = "isbn-out", Title = "CheckedOut", Author = "Author" };

        var visibleCopy = new BookCopy { Book = visibleBook };
        var checkedOutCopy = new BookCopy { Book = checkedOutBook };

        db.BookLoans.AddRange(
            new BookLoan
            {
                Book = checkedOutBook,
                BookCopy = checkedOutCopy,
                PatronId = patron.Id,
                CheckedOutByUserId = librarian.Id,
                CheckedOutAtUtc = DateTime.UtcNow,
                DueAtUtc = DateTime.UtcNow.AddDays(3)
            },
            new BookLoan
            {
                Book = visibleBook,
                BookCopy = visibleCopy,
                PatronId = otherPatron.Id,
                CheckedOutByUserId = librarian.Id,
                CheckedOutAtUtc = DateTime.UtcNow,
                DueAtUtc = DateTime.UtcNow.AddDays(3),
                ReturnedAtUtc = DateTime.UtcNow
            });

        await db.SaveChangesAsync();

        var controller = new HomeController(db, userManager)
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = PrincipalFactory.CreateHttpContext(patron.Id, patron.UserName, "Patron")
            }
        };

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<HomeIndexViewModel>(view.Model);

        Assert.True(model.IsAuthenticated);
        Assert.False(model.IsLibrarian);
        Assert.Equal(1, model.ActiveLoans);
        Assert.Single(model.Loans);
        Assert.Equal(patron.UserName, model.Loans[0].PatronName);

        Assert.Single(model.Books);
        Assert.Equal("Visible", model.Books[0].Title);
    }

    [Fact]
    public void Error_ReturnsModelWithRequestId()
    {
        using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);
        var controller = new HomeController(db, userManager)
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-123" }
            }
        };

        var result = controller.Error();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<ErrorViewModel>(view.Model);
        Assert.True(model.ShowRequestId);
        Assert.Equal("trace-123", model.RequestId);
    }
}
