namespace Library.Application.DTOs.Reports;

public class DashboardStatsDto
{
    public int TotalBooks { get; set; }
    public int AvailableBooks { get; set; }
    public int BorrowedBooks { get; set; }
    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int TotalBorrows { get; set; }
    public int ActiveBorrows { get; set; }
    public int OverdueBorrows { get; set; }
    public int TotalReservations { get; set; }
    public int ActiveReservations { get; set; }
    public decimal TotalFines { get; set; }
    public decimal OutstandingFines { get; set; }
    public DateTime ReportDate { get; set; }
}

public class BookStatisticsDto
{
    public Guid BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int BorrowedCopies { get; set; }
    public int TotalBorrows { get; set; }
    public int CurrentReservations { get; set; }
    public double PopularityScore { get; set; }
}

public class MemberActivityDto
{
    public Guid MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MembershipNumber { get; set; } = string.Empty;
    public int TotalBorrows { get; set; }
    public int CurrentBorrows { get; set; }
    public int TotalReservations { get; set; }
    public decimal TotalFines { get; set; }
    public decimal OutstandingFines { get; set; }
    public DateTime LastActivityDate { get; set; }
    public bool IsActive { get; set; }
}

public class BorrowTrendDto
{
    public DateTime Date { get; set; }
    public int Borrows { get; set; }
    public int Returns { get; set; }
    public int NetBorrows { get; set; }
}

public class OverdueReportDto
{
    public Guid TransactionId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public string MemberEmail { get; set; } = string.Empty;
    public DateTime BorrowDate { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public decimal FineAmount { get; set; }
    public string Status { get; set; } = string.Empty;
}