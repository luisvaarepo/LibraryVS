using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryValsoft.Pages.Users;

[Authorize(Roles = "Librarian")]
public class DeleteModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;
    public DeleteModel(UserManager<ApplicationUser> userManager, ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    [BindProperty]
    public string? Id { get; set; }

    public ApplicationUser? TargetUser { get; set; }

    public async Task<IActionResult> OnGetAsync(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        // Use IgnoreQueryFilters to fetch soft-deleted users as well if needed
        var user = await _dbContext.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();
        TargetUser = user;
        return Page();
    }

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
