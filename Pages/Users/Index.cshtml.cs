using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LibraryValsoft.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LibraryValsoft.Pages.Users;

[Authorize(Roles = "Librarian")]
public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IndexModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public List<UserView> Users { get; set; } = new();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? SearchTerm { get; set; }

    public class UserView
    {
        public string Id { get; set; } = default!;
        public string? Email { get; set; }
        public string? UserName { get; set; }
        public string? Role { get; set; }
    }

    public async Task OnGetAsync(int? pageNumber, int? pageSize, string? search)
    {
        PageNumber = pageNumber.GetValueOrDefault(1);
        PageSize = pageSize.GetValueOrDefault(10);
        SearchTerm = search;

        var query = _userManager.Users.AsQueryable();
        if (!string.IsNullOrEmpty(SearchTerm))
        {
            var s = SearchTerm.ToLower();
            query = query.Where(u => (u.UserName != null && u.UserName.ToLower().Contains(s)) || (u.Email != null && u.Email.ToLower().Contains(s)));
        }

        TotalCount = await query.CountAsync();
        TotalPages = (int)Math.Ceiling(TotalCount / (double)PageSize);

        var usersPage = await query.OrderBy(u => u.UserName).Skip((PageNumber - 1) * PageSize).Take(PageSize).ToListAsync();
        foreach (var u in usersPage)
        {
            var roles = await _userManager.GetRolesAsync(u);
            Users.Add(new UserView { Id = u.Id, Email = u.Email, UserName = u.UserName, Role = roles.FirstOrDefault() });
        }
    }
}
