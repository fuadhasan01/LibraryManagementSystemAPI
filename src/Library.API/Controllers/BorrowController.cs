using Library.API.Services;
using Library.Application.DTOs.Borrow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BorrowController : ControllerBase
{
    private readonly IBorrowService _borrowService;
    private readonly ILogger<BorrowController> _logger;

    public BorrowController(
        IBorrowService borrowService,
        ILogger<BorrowController> logger)
    {
        _borrowService = borrowService;
        _logger = logger;
    }

    [HttpPost("borrow")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> BorrowBook(
        [FromBody] BorrowBookRequest request)
    {
        try
        {
            var transaction = await _borrowService.BorrowBookAsync(
                request);

            return Ok(new
            {
                message = "Book borrowed successfully",
                data = transaction
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing borrow request");

            return StatusCode(500, new
            {
                message = "An error occurred while processing the borrow request"
            });
        }
    }

    [HttpPost("return")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> ReturnBook(
        [FromBody] ReturnBookRequest request)
    {
        try
        {
            var result = await _borrowService.ReturnBookAsync(
                request);

            return Ok(new
            {
                message = "Book returned successfully",
                fineAmount = result.FineAmount,
                data = result.Data
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing return request");

            return StatusCode(500, new
            {
                message = "An error occurred while processing the return request"
            });
        }
    }

    [HttpGet("transactions")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetBorrowHistory(
        [FromQuery] BorrowHistoryRequest request)
    {
        try
        {
            var result =
                await _borrowService.GetBorrowHistoryAsync(
                    request);

            return Ok(new
            {
                data = result.Data,
                page = request.Page,
                pageSize = request.PageSize,
                total = result.Total
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting borrow history");

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving borrow history"
            });
        }
    }

    [HttpGet("member/{memberId}")]
    [Authorize]
    public async Task<IActionResult> GetMemberBorrowHistory(
        Guid memberId)
    {
        try
        {
            var transactions =
                await _borrowService.GetMemberBorrowHistoryAsync(
                    memberId);

            return Ok(transactions);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting member borrow history for ID: {MemberId}",
                memberId);

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving borrow history"
            });
        }
    }

    [HttpGet("current/{memberId}")]
    [Authorize]
    public async Task<IActionResult> GetCurrentBorrows(
        Guid memberId)
    {
        try
        {
            var transactions =
                await _borrowService.GetCurrentBorrowsAsync(
                    memberId);

            return Ok(transactions);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting current borrows for member ID: {MemberId}",
                memberId);

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving current borrows"
            });
        }
    }
}