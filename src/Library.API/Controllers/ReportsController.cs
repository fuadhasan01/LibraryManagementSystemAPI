using Library.Application.DTOs.Reports;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Librarian")]
public class ReportsController : ControllerBase
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<BorrowTransaction> _borrowRepository;
    private readonly IRepository<Reservation> _reservationRepository;
    private readonly IRepository<User> _userRepository;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        IRepository<Book> bookRepository,
        IRepository<Member> memberRepository,
        IRepository<BorrowTransaction> borrowRepository,
        IRepository<Reservation> reservationRepository,
        IRepository<User> userRepository,
        ILogger<ReportsController> logger)
    {
        _bookRepository = bookRepository;
        _memberRepository = memberRepository;
        _borrowRepository = borrowRepository;
        _reservationRepository = reservationRepository;
        _userRepository = userRepository;
        _logger = logger;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardStats()
    {
        try
        {
            _logger.LogInformation("Generating dashboard statistics");

            var books = await _bookRepository.GetAllAsync();
            var members = await _memberRepository.GetAllAsync();
            var borrows = await _borrowRepository.GetAllAsync();
            var reservations = await _reservationRepository.GetAllAsync();

            var stats = new DashboardStatsDto
            {
                TotalBooks = books.Count(),
                AvailableBooks = books.Sum(b => b.AvailableCopies),
                BorrowedBooks = books.Sum(b => b.TotalCopies - b.AvailableCopies),
                TotalMembers = members.Count(),
                ActiveMembers = members.Count(m => m.IsActive),
                TotalBorrows = borrows.Count(),
                ActiveBorrows = borrows.Count(b => b.Status == BorrowStatus.Borrowed),
                OverdueBorrows = borrows.Count(b => b.Status == BorrowStatus.Overdue),
                TotalReservations = reservations.Count(),
                ActiveReservations = reservations.Count(r => r.Status == ReservationStatus.Active),
                TotalFines = borrows.Sum(b => b.FineAmount ?? 0),
                OutstandingFines = members.Sum(m => m.OutstandingFines),
                ReportDate = DateTime.UtcNow
            };

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating dashboard statistics");
            return StatusCode(500, new { message = "An error occurred while generating dashboard statistics" });
        }
    }

    [HttpGet("books/popular")]
    public async Task<IActionResult> GetPopularBooks(
        [FromQuery] int limit = 10,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            _logger.LogInformation("Getting popular books");

            var borrows = await _borrowRepository.GetAllAsync();

            if (fromDate.HasValue)
                borrows = borrows.Where(b => b.BorrowDate >= fromDate.Value);
            if (toDate.HasValue)
                borrows = borrows.Where(b => b.BorrowDate <= toDate.Value);

            var bookBorrowCounts = borrows
                .GroupBy(b => b.BookId)
                .Select(g => new
                {
                    BookId = g.Key,
                    BorrowCount = g.Count()
                })
                .OrderByDescending(x => x.BorrowCount)
                .Take(limit)
                .ToList();

            var popularBooks = new List<BookStatisticsDto>();

            foreach (var item in bookBorrowCounts)
            {
                var book = await _bookRepository.GetByIdAsync(item.BookId);
                if (book != null)
                {
                    var reservations = await _reservationRepository.FindAsync(
                        r => r.BookId == item.BookId && r.Status == ReservationStatus.Active);

                    popularBooks.Add(new BookStatisticsDto
                    {
                        BookId = book.Id,
                        Title = book.Title,
                        Author = book.Author,
                        ISBN = book.ISBN,
                        TotalCopies = book.TotalCopies,
                        AvailableCopies = book.AvailableCopies,
                        BorrowedCopies = book.TotalCopies - book.AvailableCopies,
                        TotalBorrows = item.BorrowCount,
                        CurrentReservations = reservations.Count(),
                        PopularityScore = CalculatePopularityScore(
                            item.BorrowCount,
                            book.TotalCopies,
                            reservations.Count())
                    });
                }
            }

            return Ok(popularBooks);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting popular books");
            return StatusCode(500, new { message = "An error occurred while retrieving popular books" });
        }
    }

    [HttpGet("members/active")]
    public async Task<IActionResult> GetActiveMembers(
        [FromQuery] int limit = 10,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            _logger.LogInformation("Getting active members");

            var borrows = await _borrowRepository.GetAllAsync();

            if (fromDate.HasValue)
                borrows = borrows.Where(b => b.BorrowDate >= fromDate.Value);
            if (toDate.HasValue)
                borrows = borrows.Where(b => b.BorrowDate <= toDate.Value);

            var memberActivity = borrows
                .GroupBy(b => b.MemberId)
                .Select(g => new
                {
                    MemberId = g.Key,
                    BorrowCount = g.Count(),
                    LastActivity = g.Max(b => b.BorrowDate)
                })
                .OrderByDescending(x => x.BorrowCount)
                .Take(limit)
                .ToList();

            var activeMembers = new List<MemberActivityDto>();

            foreach (var item in memberActivity)
            {
                var member = await _memberRepository.GetByIdAsync(item.MemberId);
                if (member != null)
                {
                    var user = await _userRepository.GetByIdAsync(member.UserId);
                    var reservations = await _reservationRepository.FindAsync(
                        r => r.MemberId == item.MemberId);

                    activeMembers.Add(new MemberActivityDto
                    {
                        MemberId = member.Id,
                        MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown",
                        Email = user?.Email ?? string.Empty,
                        MembershipNumber = member.MembershipNumber,
                        TotalBorrows = item.BorrowCount,
                        CurrentBorrows = member.CurrentBorrowedCount,
                        TotalReservations = reservations.Count(),
                        OutstandingFines = member.OutstandingFines,
                        LastActivityDate = item.LastActivity,
                        IsActive = member.IsActive
                    });
                }
            }

            return Ok(activeMembers);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active members");
            return StatusCode(500, new { message = "An error occurred while retrieving active members" });
        }
    }

    [HttpGet("borrows/trends")]
    public async Task<IActionResult> GetBorrowTrends(
        [FromQuery] int days = 30,
        [FromQuery] string? interval = "day") // day, week, month
    {
        try
        {
            _logger.LogInformation("Getting borrow trends for last {Days} days", days);

            var startDate = DateTime.UtcNow.AddDays(-days);
            var borrows = await _borrowRepository.FindAsync(b => b.BorrowDate >= startDate);
            var returns = borrows.Where(b => b.ReturnDate.HasValue);

            var trends = new List<BorrowTrendDto>();

            if (interval == "day")
            {
                for (var i = 0; i <= days; i++)
                {
                    var date = startDate.AddDays(i).Date;
                    trends.Add(new BorrowTrendDto
                    {
                        Date = date,
                        Borrows = borrows.Count(b => b.BorrowDate.Date == date),
                        Returns = returns.Count(r => r.ReturnDate.HasValue && r.ReturnDate.Value.Date == date),
                        NetBorrows = 0
                    });
                }
            }
            else if (interval == "week")
            {
                for (var i = 0; i <= days / 7; i++)
                {
                    var weekStart = startDate.AddDays(i * 7).Date;
                    var weekEnd = weekStart.AddDays(7);

                    trends.Add(new BorrowTrendDto
                    {
                        Date = weekStart,
                        Borrows = borrows.Count(b => b.BorrowDate.Date >= weekStart && b.BorrowDate.Date < weekEnd),
                        Returns = returns.Count(r => r.ReturnDate.HasValue &&
                            r.ReturnDate.Value.Date >= weekStart && r.ReturnDate.Value.Date < weekEnd),
                        NetBorrows = 0
                    });
                }
            }

            // Calculate net borrows
            var runningTotal = 0;
            foreach (var trend in trends)
            {
                runningTotal += trend.Borrows - trend.Returns;
                trend.NetBorrows = runningTotal;
            }

            return Ok(trends);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting borrow trends");
            return StatusCode(500, new { message = "An error occurred while retrieving borrow trends" });
        }
    }

    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdueBooks()
    {
        try
        {
            _logger.LogInformation("Getting overdue books report");

            var overdueBorrows = await _borrowRepository.FindAsync(
                b => b.Status == BorrowStatus.Overdue ||
                     (b.Status == BorrowStatus.Borrowed && b.DueDate < DateTime.UtcNow));

            var overdueReports = new List<OverdueReportDto>();

            foreach (var borrow in overdueBorrows)
            {
                var book = await _bookRepository.GetByIdAsync(borrow.BookId);
                var member = await _memberRepository.GetByIdAsync(borrow.MemberId);
                var user = member != null ? await _userRepository.GetByIdAsync(member.UserId) : null;

                var daysOverdue = (DateTime.UtcNow - borrow.DueDate).Days;
                var fineAmount = daysOverdue > 0 ? daysOverdue * 1.0m : 0;

                overdueReports.Add(new OverdueReportDto
                {
                    TransactionId = borrow.Id,
                    BookTitle = book?.Title ?? "Unknown",
                    MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown",
                    MemberEmail = user?.Email ?? string.Empty,
                    BorrowDate = borrow.BorrowDate,
                    DueDate = borrow.DueDate,
                    DaysOverdue = daysOverdue,
                    FineAmount = fineAmount,
                    Status = borrow.Status.ToString()
                });
            }

            return Ok(overdueReports);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting overdue books report");
            return StatusCode(500, new { message = "An error occurred while generating overdue report" });
        }
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> GetInventoryReport()
    {
        try
        {
            _logger.LogInformation("Getting inventory report");

            var books = await _bookRepository.GetAllAsync();

            var inventoryReport = books.Select(book => new
            {
                book.Id,
                book.Title,
                book.Author,
                book.ISBN,
                book.Genre,
                book.TotalCopies,
                book.AvailableCopies,
                book.Location,
                BorrowedCopies = book.TotalCopies - book.AvailableCopies,
                AvailabilityRate = book.TotalCopies > 0 ?
                    Math.Round((decimal)book.AvailableCopies / book.TotalCopies * 100, 2) : 0
            })
            .OrderByDescending(b => b.BorrowedCopies)
            .ToList();

            return Ok(new
            {
                totalBooks = books.Count(),
                totalCopies = books.Sum(b => b.TotalCopies),
                availableCopies = books.Sum(b => b.AvailableCopies),
                borrowedCopies = books.Sum(b => b.TotalCopies - b.AvailableCopies),
                overallAvailabilityRate = books.Sum(b => b.TotalCopies) > 0 ?
                    Math.Round((decimal)books.Sum(b => b.AvailableCopies) / books.Sum(b => b.TotalCopies) * 100, 2) : 0,
                inventory = inventoryReport
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating inventory report");
            return StatusCode(500, new { message = "An error occurred while generating inventory report" });
        }
    }

    [HttpGet("fines")]
    public async Task<IActionResult> GetFineReport()
    {
        try
        {
            _logger.LogInformation("Getting fine report");

            var members = await _memberRepository.FindAsync(m => m.OutstandingFines > 0);
            var fineReports = new List<object>();

            foreach (var member in members)
            {
                var user = await _userRepository.GetByIdAsync(member.UserId);
                var borrows = await _borrowRepository.FindAsync(
                    b => b.MemberId == member.Id && b.FineAmount > 0);

                fineReports.Add(new
                {
                    member.Id,
                    member.MembershipNumber,
                    Name = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown",
                    Email = user?.Email ?? string.Empty,
                    OutstandingFines = member.OutstandingFines,
                    TotalFinesAccumulated = borrows.Sum(b => b.FineAmount ?? 0),
                    NumberOfOverdueItems = borrows.Count(b => b.Status == BorrowStatus.Overdue),
                    LastUpdated = DateTime.UtcNow
                });
            }

            return Ok(new
            {
                totalMembersWithFines = fineReports.Count,
                totalOutstandingFines = fineReports.Sum(f => (decimal?)f.GetType().GetProperty("OutstandingFines")?.GetValue(f, null) ?? 0),
                fineReports
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating fine report");
            return StatusCode(500, new { message = "An error occurred while generating fine report" });
        }
    }

    private double CalculatePopularityScore(int borrowCount, int totalCopies, int reservationCount)
    {
        // Simple algorithm to calculate popularity
        var borrowScore = borrowCount * 0.6;
        var availabilityScore = totalCopies > 0 ? (1.0 - (double)totalCopies / (borrowCount + 1)) * 0.3 : 0;
        var reservationScore = reservationCount * 0.1;

        return Math.Round(borrowScore + availabilityScore + reservationScore, 2);
    }
}