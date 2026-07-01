using System;
using System.Linq;
using LibraryValsoft.Data;
using LibraryValsoft.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString)
           .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;

    // Allow configured demo/admin seed password like "Pass123"
    options.Password.RequireNonAlphanumeric = false;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.Configure<OpenRouterOptions>(builder.Configuration.GetSection("OpenRouter"));
builder.Services.AddHttpClient<IBookRagSearchService, OpenRouterRagSearchService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
    await BookSeedData.SeedAsync(db);
}

// Seed roles and admin user
var seedAdminEnabled = app.Configuration.GetValue<bool>("SeedAdmin:Enabled", false)
                       || (Environment.GetEnvironmentVariable("SEED_ADMIN") ?? string.Empty).ToLower() == "true";

if (seedAdminEnabled)
{
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;

        // Ensure database migrations are applied before attempting to seed Identity data.
        var logger = services.GetRequiredService<ILogger<Program>>();
        try
        {
            Console.WriteLine("[Seed] Starting database migration and seeding.");
            var db = services.GetRequiredService<ApplicationDbContext>();
            db.Database.Migrate();

            // Log the SQLite connection string and whether the file exists to help debug empty DBs
            try
            {
                var conn = db.Database.GetDbConnection();
                logger.LogInformation("Database connection string: {Conn}", conn.ConnectionString);
                Console.WriteLine($"[Seed] Database connection string: {conn.ConnectionString}");

                var cs = conn.ConnectionString ?? string.Empty;
                var dataSourcePrefix = "Data Source=";
                var idx = cs.IndexOf(dataSourcePrefix, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    var path = cs.Substring(idx + dataSourcePrefix.Length).Trim();
                    var exists = false;
                    try
                    {
                        exists = System.IO.File.Exists(path);
                    }
                    catch { }
                    logger.LogInformation("Database file path resolved for debugging: {Path}. Exists: {Exists}", path, exists);
                    Console.WriteLine($"[Seed] Database file path: {path}. Exists: {exists}");
                    // Also show AppContext.BaseDirectory to indicate working directory
                    Console.WriteLine($"[Seed] AppContext.BaseDirectory: {AppContext.BaseDirectory}");
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Unable to inspect database connection for debugging.");
                Console.WriteLine($"[Seed] Warning inspecting DB connection: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            // If migrations fail, log and rethrow to avoid seeding against an uninitialized DB.
            logger.LogError(ex, "An error occurred while migrating or initializing the database.");
            Console.WriteLine($"[Seed] Migration error: {ex.Message}");
            throw;
        }

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles = { "Librarian", "Patron" };
        foreach (var role in roles)
        {
            var exists = roleManager.RoleExistsAsync(role).GetAwaiter().GetResult();
            if (!exists)
            {
                roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
            }
        }

        var adminEmail = app.Configuration.GetValue<string>("SeedAdmin:AdminEmail") ?? "admin@library.local";
        var adminUserName = app.Configuration.GetValue<string>("SeedAdmin:AdminUserName") ?? "admin";
        var adminPassword = app.Configuration.GetValue<string>("SeedAdmin:AdminPassword") ?? "Pass123";
        var patronEmail = app.Configuration.GetValue<string>("SeedAdmin:PatronEmail") ?? "user@library.local";
        var patronPassword = app.Configuration.GetValue<string>("SeedAdmin:PatronPassword") ?? "Pass123";

        var admin = userManager.FindByEmailAsync(adminEmail).GetAwaiter().GetResult();
        if (admin == null)
        {
            // Use email as the username so the default Identity login (which posts Email) works
            var adminUser = new ApplicationUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
            var createResult = userManager.CreateAsync(adminUser, adminPassword).GetAwaiter().GetResult();
            if (createResult.Succeeded)
            {
                userManager.AddToRoleAsync(adminUser, "Librarian").GetAwaiter().GetResult();
                Console.WriteLine($"[Seed] Admin user created: {adminEmail}");
            }
            else
            {
                var createErrors = string.Join(';', createResult.Errors.Select(e => e.Description));
                logger.LogWarning("Failed to create seeded admin user: {Errors}", createErrors);
                Console.WriteLine($"[Seed] Failed to create admin user: {createErrors}");
            }
        }
        else
        {
            // If the existing seeded user uses a different username (e.g., 'admin'), update it to the email
            if (!string.Equals(admin.UserName, adminEmail, StringComparison.OrdinalIgnoreCase))
            {
                admin.UserName = adminEmail;
                var updateResult = userManager.UpdateAsync(admin).GetAwaiter().GetResult();
                if (!updateResult.Succeeded)
                {
                    logger.LogWarning("Failed to update seeded admin username: {Errors}", string.Join(';', updateResult.Errors.Select(e => e.Description)));
                }
            }

            // Ensure existing admin has the expected password so login works with configured seed credentials
            var passwordCheck = userManager.CheckPasswordAsync(admin, adminPassword).GetAwaiter().GetResult();
            if (!passwordCheck)
            {
                var removePasswordResult = userManager.RemovePasswordAsync(admin).GetAwaiter().GetResult();
                if (!removePasswordResult.Succeeded)
                {
                    logger.LogWarning("Failed to remove existing admin password: {Errors}", string.Join(';', removePasswordResult.Errors.Select(e => e.Description)));
                }

                var addPasswordResult = userManager.AddPasswordAsync(admin, adminPassword).GetAwaiter().GetResult();
                if (!addPasswordResult.Succeeded)
                {
                    logger.LogWarning("Failed to set seeded admin password: {Errors}", string.Join(';', addPasswordResult.Errors.Select(e => e.Description)));
                    Console.WriteLine($"[Seed] Failed to set admin password: {string.Join(';', addPasswordResult.Errors.Select(e => e.Description))}");
                }
                else
                {
                    Console.WriteLine($"[Seed] Admin password reset for: {adminEmail}");
                }
            }
        }

        var patron = userManager.FindByEmailAsync(patronEmail).GetAwaiter().GetResult();
        if (patron == null)
        {
            var patronUser = new ApplicationUser { UserName = patronEmail, Email = patronEmail, EmailConfirmed = true };
            var createResult = userManager.CreateAsync(patronUser, patronPassword).GetAwaiter().GetResult();
            if (createResult.Succeeded)
            {
                userManager.AddToRoleAsync(patronUser, "Patron").GetAwaiter().GetResult();
                Console.WriteLine($"[Seed] Patron user created: {patronEmail}");
            }
            else
            {
                var createErrors = string.Join(';', createResult.Errors.Select(e => e.Description));
                logger.LogWarning("Failed to create seeded patron user: {Errors}", createErrors);
                Console.WriteLine($"[Seed] Failed to create patron user: {createErrors}");
            }
        }
        else
        {
            if (!string.Equals(patron.UserName, patronEmail, StringComparison.OrdinalIgnoreCase))
            {
                patron.UserName = patronEmail;
                var updateResult = userManager.UpdateAsync(patron).GetAwaiter().GetResult();
                if (!updateResult.Succeeded)
                {
                    logger.LogWarning("Failed to update seeded patron username: {Errors}", string.Join(';', updateResult.Errors.Select(e => e.Description)));
                }
            }

            var inPatronRole = userManager.IsInRoleAsync(patron, "Patron").GetAwaiter().GetResult();
            if (!inPatronRole)
            {
                userManager.AddToRoleAsync(patron, "Patron").GetAwaiter().GetResult();
            }

            var passwordCheck = userManager.CheckPasswordAsync(patron, patronPassword).GetAwaiter().GetResult();
            if (!passwordCheck)
            {
                var removePasswordResult = userManager.RemovePasswordAsync(patron).GetAwaiter().GetResult();
                if (!removePasswordResult.Succeeded)
                {
                    logger.LogWarning("Failed to remove existing patron password: {Errors}", string.Join(';', removePasswordResult.Errors.Select(e => e.Description)));
                }

                var addPasswordResult = userManager.AddPasswordAsync(patron, patronPassword).GetAwaiter().GetResult();
                if (!addPasswordResult.Succeeded)
                {
                    logger.LogWarning("Failed to set seeded patron password: {Errors}", string.Join(';', addPasswordResult.Errors.Select(e => e.Description)));
                    Console.WriteLine($"[Seed] Failed to set patron password: {string.Join(';', addPasswordResult.Errors.Select(e => e.Description))}");
                }
                else
                {
                    Console.WriteLine($"[Seed] Patron password reset for: {patronEmail}");
                }
            }
        }
    }
}

app.Run();
