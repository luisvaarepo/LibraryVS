using LibraryValsoft.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Tests.TestHelpers;

internal static class DbContextFactory
{
    public static ApplicationDbContext Create(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString("N"))
            .Options;

        return new ApplicationDbContext(options);
    }
}
