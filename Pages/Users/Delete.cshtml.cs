using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryValsoft.Pages.Users;

[Authorize(Roles = "Librarian")]
/// <summary>
/// Handles librarian-driven soft deletion of user accounts.
/// </summary>
public class DeleteModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;
    /// <summary>
    /// Creates the user delete page model.
    /// </summary>
    /// <param name="userManager">Identity manager used to identify the acting librarian.</param>
    /// <param name="dbContext">Database context used to load and update users and audits.</param>
    public DeleteModel(UserManager<ApplicationUser> userManager, ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    [BindProperty]
    public string? Id { get; set; }

    public ApplicationUser? TargetUser { get; set; }

    /// <summary>
    /// Loads a confirmation page for the target user before deletion.
    /// </summary>
    /// <param name="id">Identifier of the user to preview for deletion.</param>
    /// <returns>The confirmation page or not-found response.</returns>
    public async Task<IActionResult> OnGetAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        // Use IgnoreQueryFilters to fetch soft-deleted users as well if needed
        var user = await _dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();
        TargetUser = user;
        return Page();
    }

    /// <summary>
    /// Soft-deletes the selected user and records an audit entry.
    /// </summary>
    /// <param name="id">Identifier of the user to soft-delete.</param>
    /// <returns>A redirect to the users list or not-found response.</returns>
    public async Task<IActionResult> OnPostAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var user = await _dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();

        // Soft-delete: mark as deleted and prevent login by locking out
        user.IsDeleted = true;
        user.DeletedAt = System.DateTime.UtcNow;
        user.LockoutEnabled = true;
        user.LockoutEnd = System.DateTimeOffset.MaxValue;

        _dbContext.Users.Update(user);
        await _dbContext.SaveChangesAsync();

        // Audit
        var performedById = _userManager.GetUserId(User) ?? "";
        var audit = new AdminAudit
        {
            Action = "DeleteUser",
            PerformedById = performedById,
            PerformedByUserName = User.Identity?.Name,
            TargetUserId = user.Id,
            TargetUserName = user.UserName,
            TimestampUtc = System.DateTime.UtcNow,
            Details = "Soft-deleted user"
        };
        _dbContext.AdminAudits.Add(audit);
        await _dbContext.SaveChangesAsync();

        return RedirectToPage("/Users/Index");
    }
}
