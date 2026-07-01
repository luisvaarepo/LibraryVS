using System.Diagnostics;
using LibraryValsoft.Data;
using LibraryValsoft.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryValsoft.Controllers
{
    /// <summary>
    /// Serves the home dashboard and static pages with role-aware summaries.
    /// </summary>
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly UserManager<ApplicationUser> _userManager;

        /// <summary>
        /// Creates the home controller with required services.
        /// </summary>
        /// <param name="dbContext">Database context used to query dashboard data.</param>
        /// <param name="userManager">Identity manager used to read signed-in user information.</param>
        public HomeController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
        {
            _dbContext = dbContext;
            _userManager = userManager;
        }

        /// <summary>
        /// Builds and returns the home dashboard tailored to the visitor's role.
        /// </summary>
        /// <returns>A home view containing guest, patron, or librarian dashboard data.</returns>
        public async Task<IActionResult> Index()
        {
            var model = new HomeIndexViewModel
            {
                IsAuthenticated = User.Identity?.IsAuthenticated == true,
                IsLibrarian = User.IsInRole("Librarian"),
                UserDisplayName = User.Identity?.Name
            };

            if (!model.IsAuthenticated)
            {
                return View(model);
            }

            if (model.IsLibrarian)
            {
                model.TotalBooks = await _dbContext.Books.IgnoreQueryFilters().CountAsync();
                model.TotalCopies = await _dbContext.BookCopies.IgnoreQueryFilters().CountAsync();
                model.ActiveLoans = await _dbContext.BookLoans.CountAsync(l => l.ReturnedAtUtc == null);

                model.Books = await _dbContext.Books.AsNoTracking()
                    .IgnoreQueryFilters()
                    .Select(b => new HomeIndexViewModel.DashboardBookViewModel
                    {
                        Id = b.Id,
                        Title = b.Title,
                        Author = b.Author,
                        TotalCopies = b.Copies.Count(),
                        AvailableCopies = b.Copies.Count(c => !c.Loans.Any(l => l.ReturnedAtUtc == null))
                    })
                    .OrderByDescending(b => b.AvailableCopies)
                    .ThenBy(b => b.Title)
                    .Take(6)
                    .ToListAsync();

                model.Loans = await _dbContext.BookLoans.AsNoTracking()
                    .Where(l => l.ReturnedAtUtc == null)
                    .OrderByDescending(l => l.CheckedOutAtUtc)
                    .Take(8)
                    .Select(l => new HomeIndexViewModel.DashboardLoanViewModel
                    {
                        LoanId = l.Id,
                        BookId = l.BookId,
                        CopyId = l.BookCopyId,
                        BookTitle = l.Book.Title,
                        CopyLabel = l.BookCopyId.ToString(),
                        PatronName = l.Patron.UserName ?? l.Patron.Email ?? l.PatronId,
                        ProcessedBy = l.CheckedOutByUser.UserName ?? l.CheckedOutByUser.Email ?? l.CheckedOutByUserId,
                        CheckedOutAtUtc = l.CheckedOutAtUtc,
                        DueAtUtc = l.DueAtUtc,
                        IsOverdue = l.DueAtUtc.HasValue && l.DueAtUtc < DateTime.UtcNow
                    })
                    .ToListAsync();
            }
            else
            {
                var userId = _userManager.GetUserId(User);
                model.ActiveLoans = await _dbContext.BookLoans.CountAsync(l => l.PatronId == userId && l.ReturnedAtUtc == null);

                model.Loans = await _dbContext.BookLoans.AsNoTracking()
                    .Where(l => l.PatronId == userId && l.ReturnedAtUtc == null)
                    .OrderByDescending(l => l.CheckedOutAtUtc)
                    .Select(l => new HomeIndexViewModel.DashboardLoanViewModel
                    {
                        LoanId = l.Id,
                        BookId = l.BookId,
                        CopyId = l.BookCopyId,
                        BookTitle = l.Book.Title,
                        CopyLabel = l.BookCopyId.ToString(),
                        PatronName = l.Patron.UserName ?? l.Patron.Email ?? l.PatronId,
                        ProcessedBy = l.CheckedOutByUser.UserName ?? l.CheckedOutByUser.Email ?? l.CheckedOutByUserId,
                        CheckedOutAtUtc = l.CheckedOutAtUtc,
                        DueAtUtc = l.DueAtUtc,
                        IsOverdue = l.DueAtUtc.HasValue && l.DueAtUtc < DateTime.UtcNow
                    })
                    .ToListAsync();

                model.Books = await _dbContext.Books.AsNoTracking()
                    .Where(b => b.Copies.Any(c => !c.Loans.Any(l => l.ReturnedAtUtc == null)))
                    .OrderBy(b => b.Title)
                    .Take(6)
                    .Select(b => new HomeIndexViewModel.DashboardBookViewModel
                    {
                        Id = b.Id,
                        Title = b.Title,
                        Author = b.Author,
                        TotalCopies = b.Copies.Count(),
                        AvailableCopies = b.Copies.Count(c => !c.Loans.Any(l => l.ReturnedAtUtc == null))
                    })
                    .ToListAsync();
            }

            return View(model);
        }

        /// <summary>
        /// Returns the static privacy information page.
        /// </summary>
        /// <returns>The privacy view.</returns>
        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Returns a friendly error page with request tracking information.
        /// </summary>
        /// <returns>The error view model containing the current request identifier.</returns>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
