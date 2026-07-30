using Library.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Librarian")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        IReportService reportService,
        ILogger<ReportsController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardStats()
    {
        try
        {
            var stats =
                await _reportService.GetDashboardStatsAsync();

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error generating dashboard statistics");

            return StatusCode(500, new
            {
                message =
                    "An error occurred while generating dashboard statistics"
            });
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
            var books =
                await _reportService.GetPopularBooksAsync(
                    limit,
                    fromDate,
                    toDate);

            return Ok(books);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting popular books");

            return StatusCode(500, new
            {
                message =
                    "An error occurred while retrieving popular books"
            });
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
            var members =
                await _reportService.GetActiveMembersAsync(
                    limit,
                    fromDate,
                    toDate);

            return Ok(members);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting active members");

            return StatusCode(500, new
            {
                message =
                    "An error occurred while retrieving active members"
            });
        }
    }

    [HttpGet("borrows/trends")]
    public async Task<IActionResult> GetBorrowTrends(
        [FromQuery] int days = 30,
        [FromQuery] string interval = "day")
    {
        try
        {
            var trends =
                await _reportService.GetBorrowTrendsAsync(
                    days,
                    interval);

            return Ok(trends);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting borrow trends");

            return StatusCode(500, new
            {
                message =
                    "An error occurred while retrieving borrow trends"
            });
        }
    }

    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdueBooks()
    {
        try
        {
            var reports =
                await _reportService.GetOverdueBooksAsync();

            return Ok(reports);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting overdue books report");

            return StatusCode(500, new
            {
                message =
                    "An error occurred while generating overdue report"
            });
        }
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> GetInventoryReport()
    {
        try
        {
            var report =
                await _reportService.GetInventoryReportAsync();

            return Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error generating inventory report");

            return StatusCode(500, new
            {
                message =
                    "An error occurred while generating inventory report"
            });
        }
    }

    [HttpGet("fines")]
    public async Task<IActionResult> GetFineReport()
    {
        try
        {
            var report =
                await _reportService.GetFineReportAsync();

            return Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error generating fine report");

            return StatusCode(500, new
            {
                message =
                    "An error occurred while generating fine report"
            });
        }
    }
}