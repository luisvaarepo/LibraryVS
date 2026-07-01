using System;
using System.Collections.Generic;

namespace LibraryValsoft.Models;

public class HomeIndexViewModel
{
    public bool IsAuthenticated { get; set; }

    public bool IsLibrarian { get; set; }

    public string? UserDisplayName { get; set; }

    public int TotalBooks { get; set; }

    public int TotalCopies { get; set; }

    public int ActiveLoans { get; set; }

    public List<DashboardBookViewModel> Books { get; set; } = new();

    public List<DashboardLoanViewModel> Loans { get; set; } = new();

    public class DashboardBookViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public int AvailableCopies { get; set; }
        public int TotalCopies { get; set; }
    }

    public class DashboardLoanViewModel
    {
        public int LoanId { get; set; }
        public int BookId { get; set; }
        public int CopyId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public string CopyLabel { get; set; } = string.Empty;
        public string PatronName { get; set; } = string.Empty;
        public string ProcessedBy { get; set; } = string.Empty;
        public DateTime CheckedOutAtUtc { get; set; }
        public DateTime? DueAtUtc { get; set; }
        public bool IsOverdue { get; set; }
    }
}
