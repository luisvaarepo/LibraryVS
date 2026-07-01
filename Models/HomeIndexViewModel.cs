using System;
using System.Collections.Generic;

namespace LibraryValsoft.Models;

/// <summary>
/// Supplies role-aware dashboard data for the home page.
/// </summary>
public class HomeIndexViewModel
{
    /// <summary>
    /// Indicates whether the current visitor is signed in.
    /// </summary>
    public bool IsAuthenticated { get; set; }

    /// <summary>
    /// Indicates whether the signed-in user has the Librarian role.
    /// </summary>
    public bool IsLibrarian { get; set; }

    /// <summary>
    /// Friendly name shown at the top of the dashboard.
    /// </summary>
    public string? UserDisplayName { get; set; }

    /// <summary>
    /// Total number of book titles (shown for librarian view).
    /// </summary>
    public int TotalBooks { get; set; }

    /// <summary>
    /// Total number of physical copies (shown for librarian view).
    /// </summary>
    public int TotalCopies { get; set; }

    /// <summary>
    /// Number of currently active (not returned) loans.
    /// </summary>
    public int ActiveLoans { get; set; }

    /// <summary>
    /// Books preview list used in dashboard cards.
    /// </summary>
    public List<DashboardBookViewModel> Books { get; set; } = new();

    /// <summary>
    /// Loans preview list used in dashboard cards.
    /// </summary>
    public List<DashboardLoanViewModel> Loans { get; set; } = new();

    /// <summary>
    /// Lightweight book card row shown on the dashboard.
    /// </summary>
    public class DashboardBookViewModel
    {
        /// <summary>
        /// Book identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Book title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Book author.
        /// </summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>
        /// Count of copies currently available.
        /// </summary>
        public int AvailableCopies { get; set; }

        /// <summary>
        /// Total number of copies owned.
        /// </summary>
        public int TotalCopies { get; set; }
    }

    /// <summary>
    /// Lightweight loan row shown on the dashboard.
    /// </summary>
    public class DashboardLoanViewModel
    {
        /// <summary>
        /// Loan identifier.
        /// </summary>
        public int LoanId { get; set; }

        /// <summary>
        /// Book identifier for navigation.
        /// </summary>
        public int BookId { get; set; }

        /// <summary>
        /// Physical copy identifier.
        /// </summary>
        public int CopyId { get; set; }

        /// <summary>
        /// Human-readable book title.
        /// </summary>
        public string BookTitle { get; set; } = string.Empty;

        /// <summary>
        /// Copy label shown in UI.
        /// </summary>
        public string CopyLabel { get; set; } = string.Empty;

        /// <summary>
        /// Borrower display name.
        /// </summary>
        public string PatronName { get; set; } = string.Empty;

        /// <summary>
        /// Staff or user account that processed checkout.
        /// </summary>
        public string ProcessedBy { get; set; } = string.Empty;

        /// <summary>
        /// UTC checkout timestamp.
        /// </summary>
        public DateTime CheckedOutAtUtc { get; set; }

        /// <summary>
        /// UTC due date when present.
        /// </summary>
        public DateTime? DueAtUtc { get; set; }

        /// <summary>
        /// True when the due date has passed and item is overdue.
        /// </summary>
        public bool IsOverdue { get; set; }
    }
}
