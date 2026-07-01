using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Pages.Users;

[Authorize(Roles = "Librarian")]
/// <summary>
/// Lists soft-deleted users and supports restoring accounts.
/// </summary>
public class DeletedModel : PageModel
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    /// <summary>
    /// Creates the deleted-users page model.
    /// </summary>
    /// <param name="dbContext">Database context used to query and restore soft-deleted users.</param>
    /// <param name="userManager">Identity manager used to identify the acting librarian.</param>
    public DeletedModel(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public List<ApplicationUser> Users { get; set; } = new();

    /// <summary>
    /// Loads all users currently marked as soft-deleted.
    /// </summary>
    public async Task OnGetAsync()
    {
        Users = await _dbContext.Users.IgnoreQueryFilters().Where(u => u.IsDeleted).OrderByDescending(u => u.DeletedAt).ToListAsync();
    }

    /// <summary>
    /// Restores a previously soft-deleted user and records an audit entry.
    /// </summary>
    /// <param name="id">Identifier of the user account to restore.</param>
    /// <returns>A redirect back to the same page or not-found response.</returns>
    public async Task<IActionResult> OnPostRestoreAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var user = await _dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();

        user.IsDeleted = false;
        user.DeletedAt = null;
        user.LockoutEnabled = false;
        user.LockoutEnd = null;

        _dbContext.Users.Update(user);
        await _dbContext.SaveChangesAsync();

        var performedById = _userManager.GetUserId(User) ?? string.Empty;
        var audit = new AdminAudit
        {
            Action = "RestoreUser",
            PerformedById = performedById,
            PerformedByUserName = User.Identity?.Name,
            TargetUserId = user.Id,
            TargetUserName = user.UserName,
            TimestampUtc = System.DateTime.UtcNow,
            Details = "Restored soft-deleted user"
        };
        _dbContext.AdminAudits.Add(audit);
        await _dbContext.SaveChangesAsync();

        return RedirectToPage();
    }
}
