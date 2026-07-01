using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryValsoft.Pages.Users;

[Authorize]
/// <summary>
/// Allows users to edit their own profile and librarians to edit users and roles.
/// </summary>
public class EditModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ApplicationDbContext _dbContext;

    /// <summary>
    /// Creates the user edit page model.
    /// </summary>
    /// <param name="userManager">Identity manager used for user lookups and updates.</param>
    /// <param name="roleManager">Role manager used to list available roles.</param>
    /// <param name="dbContext">Database context used for audit logging.</param>
    public EditModel(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IList<string> AllRoles { get; set; } = new List<string>();

    public string? TargetUserId { get; set; }

    /// <summary>
    /// Form fields used to update a user profile and role.
    /// </summary>
    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = default!;

        [Required]
        public string UserName { get; set; } = default!;

        public string? PhoneNumber { get; set; }

        public string? Role { get; set; }
    }

    /// <summary>
    /// Loads user data into the edit form.
    /// </summary>
    /// <param name="id">Optional target user identifier; defaults to current user.</param>
    /// <returns>The edit page or access-denied/not-found response.</returns>
    public async Task<IActionResult> OnGetAsync(string? id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(id)) id = currentUserId;

        // If user is not librarian they may only edit themselves
        var isLibrarian = User.IsInRole("Librarian");
        if (!isLibrarian && id != currentUserId)
        {
            return RedirectToPage("/Account/AccessDenied", new { area = "Identity" });
        }

        var user = await _userManager.FindByIdAsync(id!);
        if (user == null)
        {
            return NotFound();
        }

        TargetUserId = user.Id;
        Input = new InputModel
        {
            Email = user.Email ?? string.Empty,
            UserName = user.UserName ?? string.Empty,
            PhoneNumber = user.PhoneNumber
        };

        AllRoles = _roleManager.Roles.Select(r => r.Name!).ToList();

        if (isLibrarian)
        {
            var roles = await _userManager.GetRolesAsync(user);
            Input.Role = roles.FirstOrDefault();
        }

        return Page();
    }

    /// <summary>
    /// Applies submitted profile changes and role changes (librarian only), then audits changes.
    /// </summary>
    /// <param name="id">Optional target user identifier; defaults to current user.</param>
    /// <returns>A redirect to users index on success or page/access-denied/not-found response.</returns>
    public async Task<IActionResult> OnPostAsync(string? id)
    {
        var currentUserId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(id)) id = currentUserId;

        var isLibrarian = User.IsInRole("Librarian");
        if (!isLibrarian && id != currentUserId)
        {
            return RedirectToPage("/Account/AccessDenied", new { area = "Identity" });
        }

        var user = await _userManager.FindByIdAsync(id!);
        if (user == null) return NotFound();

        // Keep original values for audit
        var origEmail = user.Email;
        var origUserName = user.UserName;
        var origPhone = user.PhoneNumber;
        var origRoles = await _userManager.GetRolesAsync(user);
        if (user == null) return NotFound();

        if (!ModelState.IsValid)
        {
            AllRoles = _roleManager.Roles.Select(r => r.Name!).ToList();
            return Page();
        }

        // Update basic fields
        if (user.Email != Input.Email)
        {
            var setEmail = await _userManager.SetEmailAsync(user, Input.Email);
            if (!setEmail.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Failed to set email");
                AllRoles = _roleManager.Roles.Select(r => r.Name!).ToList();
                return Page();
            }
        }

        if (user.UserName != Input.UserName)
        {
            var setUserName = await _userManager.SetUserNameAsync(user, Input.UserName);
            if (!setUserName.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Failed to set username");
                AllRoles = _roleManager.Roles.Select(r => r.Name!).ToList();
                return Page();
            }
        }

        if (user.PhoneNumber != Input.PhoneNumber)
        {
            var setPhone = await _userManager.SetPhoneNumberAsync(user, Input.PhoneNumber);
            if (!setPhone.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Failed to set phone number");
                AllRoles = _roleManager.Roles.Select(r => r.Name!).ToList();
                return Page();
            }
        }

        // Update roles only if librarian
        if (isLibrarian && !string.IsNullOrEmpty(Input.Role))
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Failed to remove existing roles");
                AllRoles = _roleManager.Roles.Select(r => r.Name!).ToList();
                return Page();
            }

            var addResult = await _userManager.AddToRoleAsync(user, Input.Role);
            if (!addResult.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Failed to add role");
                AllRoles = _roleManager.Roles.Select(r => r.Name!).ToList();
                return Page();
            }
        }

        // If performed by librarian and edits were made, record audit
        if (isLibrarian)
        {
            var changes = new System.Text.StringBuilder();
            if (origEmail != user.Email) changes.AppendLine($"Email: '{origEmail}' => '{user.Email}'");
            if (origUserName != user.UserName) changes.AppendLine($"UserName: '{origUserName}' => '{user.UserName}'");
            if (origPhone != user.PhoneNumber) changes.AppendLine($"Phone: '{origPhone}' => '{user.PhoneNumber}'");
            var newRoles = await _userManager.GetRolesAsync(user);
            if (!Enumerable.SequenceEqual(origRoles.OrderBy(r => r), newRoles.OrderBy(r => r)))
            {
                changes.AppendLine($"Roles: '{string.Join(",", origRoles)}' => '{string.Join(",", newRoles)}'");
            }

            if (changes.Length > 0)
            {
                var audit = new AdminAudit
                {
                    Action = "EditUser",
                    PerformedById = _userManager.GetUserId(User) ?? string.Empty,
                    PerformedByUserName = User.Identity?.Name,
                    TargetUserId = user.Id,
                    TargetUserName = user.UserName,
                    TimestampUtc = System.DateTime.UtcNow,
                    Details = changes.ToString()
                };
                _dbContext.AdminAudits.Add(audit);
                await _dbContext.SaveChangesAsync();
            }
        }

        return RedirectToPage("/Users/Index");
    }
}
