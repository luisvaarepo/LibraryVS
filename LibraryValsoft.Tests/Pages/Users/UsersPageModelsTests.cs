using LibraryValsoft.Data;
using LibraryValsoft.Pages.Users;
using LibraryValsoft.Tests.TestHelpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Tests.Pages.Users;

public class UsersPageModelsTests
{
    [Fact]
    public async Task UsersIndex_OnGetAsync_AppliesSearchAndPagination()
    {
        await using var db = DbContextFactory.Create();
        var roleManager = IdentityFactory.CreateRoleManager(db);
        var userManager = IdentityFactory.CreateUserManager(db);

        await roleManager.CreateAsync(new Microsoft.AspNetCore.Identity.IdentityRole("Patron") { NormalizedName = "PATRON" });

        for (var i = 1; i <= 12; i++)
        {
            var user = new ApplicationUser
            {
                UserName = $"user{i}",
                NormalizedUserName = $"USER{i}",
                Email = $"user{i}@test.local",
                NormalizedEmail = $"USER{i}@TEST.LOCAL"
            };
            await userManager.CreateAsync(user, "Pass123!");
            await userManager.AddToRoleAsync(user, "Patron");
        }

        var model = new IndexModel(userManager);
        await model.OnGetAsync(pageNumber: 2, pageSize: 5, search: "user");

        Assert.Equal(2, model.PageNumber);
        Assert.Equal(5, model.PageSize);
        Assert.Equal(12, model.TotalCount);
        Assert.Equal(3, model.TotalPages);
        Assert.Equal(5, model.Users.Count);
        Assert.All(model.Users, u => Assert.Equal("Patron", u.Role));
    }

    [Fact]
    public async Task Edit_OnGetAsync_RedirectsToAccessDenied_WhenNonLibrarianEditsAnotherUser()
    {
        await using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);
        var roleManager = IdentityFactory.CreateRoleManager(db);

        var current = new ApplicationUser { UserName = "current", NormalizedUserName = "CURRENT", Email = "current@test.local", NormalizedEmail = "CURRENT@TEST.LOCAL" };
        var target = new ApplicationUser { UserName = "target", NormalizedUserName = "TARGET", Email = "target@test.local", NormalizedEmail = "TARGET@TEST.LOCAL" };
        await userManager.CreateAsync(current, "Pass123!");
        await userManager.CreateAsync(target, "Pass123!");

        var model = new EditModel(userManager, roleManager, db)
        {
            PageContext = new PageContext { HttpContext = PrincipalFactory.CreateHttpContext(current.Id, current.UserName, "Patron") }
        };

        var result = await model.OnGetAsync(target.Id);

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Account/AccessDenied", redirect.PageName);
    }

    [Fact]
    public async Task Edit_OnPostAsync_AsLibrarian_UpdatesRoleAndWritesAudit()
    {
        await using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);
        var roleManager = IdentityFactory.CreateRoleManager(db);

        await roleManager.CreateAsync(new Microsoft.AspNetCore.Identity.IdentityRole("Librarian") { NormalizedName = "LIBRARIAN" });
        await roleManager.CreateAsync(new Microsoft.AspNetCore.Identity.IdentityRole("Patron") { NormalizedName = "PATRON" });

        var librarian = new ApplicationUser { UserName = "lib", NormalizedUserName = "LIB", Email = "lib@test.local", NormalizedEmail = "LIB@TEST.LOCAL" };
        var target = new ApplicationUser { UserName = "target", NormalizedUserName = "TARGET", Email = "target@test.local", NormalizedEmail = "TARGET@TEST.LOCAL" };
        await userManager.CreateAsync(librarian, "Pass123!");
        await userManager.CreateAsync(target, "Pass123!");
        await userManager.AddToRoleAsync(target, "Patron");

        var model = new EditModel(userManager, roleManager, db)
        {
            PageContext = new PageContext { HttpContext = PrincipalFactory.CreateHttpContext(librarian.Id, librarian.UserName, "Librarian") },
            Input = new EditModel.InputModel
            {
                Email = "target-updated@test.local",
                UserName = "target-updated",
                PhoneNumber = "111",
                Role = "Librarian"
            }
        };

        var result = await model.OnPostAsync(target.Id);

        Assert.IsType<RedirectToPageResult>(result);

        var updated = await userManager.FindByIdAsync(target.Id);
        Assert.NotNull(updated);
        Assert.Equal("target-updated@test.local", updated!.Email);
        Assert.True(await userManager.IsInRoleAsync(updated, "Librarian"));

        var audit = await db.AdminAudits.SingleAsync();
        Assert.Equal("EditUser", audit.Action);
        Assert.Equal(target.Id, audit.TargetUserId);
        Assert.Contains("Roles", audit.Details ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Delete_OnPostAsync_SoftDeletesUser_AndCreatesAudit()
    {
        await using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);

        var librarian = new ApplicationUser { UserName = "lib", NormalizedUserName = "LIB", Email = "lib@test.local", NormalizedEmail = "LIB@TEST.LOCAL" };
        var target = new ApplicationUser { UserName = "target", NormalizedUserName = "TARGET", Email = "target@test.local", NormalizedEmail = "TARGET@TEST.LOCAL" };
        await userManager.CreateAsync(librarian, "Pass123!");
        await userManager.CreateAsync(target, "Pass123!");

        var model = new DeleteModel(userManager, db)
        {
            PageContext = new PageContext { HttpContext = PrincipalFactory.CreateHttpContext(librarian.Id, librarian.UserName, "Librarian") }
        };

        var result = await model.OnPostAsync(target.Id);

        Assert.IsType<RedirectToPageResult>(result);

        var saved = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == target.Id);
        Assert.True(saved.IsDeleted);
        Assert.True(saved.LockoutEnabled);
        Assert.NotNull(saved.LockoutEnd);

        var audit = await db.AdminAudits.SingleAsync();
        Assert.Equal("DeleteUser", audit.Action);
        Assert.Equal(target.Id, audit.TargetUserId);
    }

    [Fact]
    public async Task Deleted_OnPostRestoreAsync_RestoresUser_AndCreatesAudit()
    {
        await using var db = DbContextFactory.Create();
        var userManager = IdentityFactory.CreateUserManager(db);

        var librarian = new ApplicationUser { UserName = "lib", NormalizedUserName = "LIB", Email = "lib@test.local", NormalizedEmail = "LIB@TEST.LOCAL" };
        var deleted = new ApplicationUser
        {
            UserName = "deleted",
            NormalizedUserName = "DELETED",
            Email = "deleted@test.local",
            NormalizedEmail = "DELETED@TEST.LOCAL",
            IsDeleted = true,
            DeletedAt = DateTime.UtcNow,
            LockoutEnabled = true,
            LockoutEnd = DateTimeOffset.MaxValue
        };

        await userManager.CreateAsync(librarian, "Pass123!");
        await userManager.CreateAsync(deleted, "Pass123!");

        var row = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Email == "deleted@test.local");
        row.IsDeleted = true;
        row.DeletedAt = DateTime.UtcNow;
        row.LockoutEnabled = true;
        row.LockoutEnd = DateTimeOffset.MaxValue;
        await db.SaveChangesAsync();

        var model = new DeletedModel(db, userManager)
        {
            PageContext = new PageContext { HttpContext = PrincipalFactory.CreateHttpContext(librarian.Id, librarian.UserName, "Librarian") }
        };

        var result = await model.OnPostRestoreAsync(row.Id);

        Assert.IsType<RedirectToPageResult>(result);

        var restored = await db.Users.IgnoreQueryFilters().SingleAsync(u => u.Id == row.Id);
        Assert.False(restored.IsDeleted);
        Assert.Null(restored.DeletedAt);
        Assert.False(restored.LockoutEnabled);
        Assert.Null(restored.LockoutEnd);

        var audit = await db.AdminAudits.SingleAsync();
        Assert.Equal("RestoreUser", audit.Action);
        Assert.Equal(row.Id, audit.TargetUserId);
    }
}
