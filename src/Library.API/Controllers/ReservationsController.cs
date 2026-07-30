using Library.API.Services;
using Library.Application.DTOs.Reservation;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReservationsController : ControllerBase
{
    private readonly IReservationService _reservationService;
    private readonly ILogger<ReservationsController> _logger;

    public ReservationsController(IReservationService reservationService, ILogger<ReservationsController> logger)
    {
        _reservationService = reservationService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetAllReservations(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] Guid? bookId = null,
        [FromQuery] Guid? memberId = null,
        [FromQuery] ReservationStatus? status = null)
    {
        try
        {
            var result = await _reservationService.GetAllReservationsAsync(page, pageSize, bookId, memberId, status);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reservations");
            return StatusCode(500, new { message = "An error occurred while retrieving reservations" });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetReservationById(Guid id)
    {
        try
        {
            return Ok(await _reservationService.GetReservationByIdAsync(id));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reservation with ID: {ReservationId}", id);
            return StatusCode(500, new { message = "An error occurred while retrieving the reservation" });
        }
    }

    [HttpGet("book/{bookId}")]
    public async Task<IActionResult> GetReservationsForBook(Guid bookId)
    {
        try
        {
            return Ok(await _reservationService.GetReservationsForBookAsync(bookId));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reservations for book ID: {BookId}", bookId);
            return StatusCode(500, new { message = "An error occurred while retrieving book reservations" });
        }
    }

    [HttpGet("member/{memberId}")]
    public async Task<IActionResult> GetReservationsForMember(Guid memberId)
    {
        try
        {
            return Ok(await _reservationService.GetReservationsForMemberAsync(memberId));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reservations for member ID: {MemberId}", memberId);
            return StatusCode(500, new { message = "An error occurred while retrieving member reservations" });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> CreateReservation([FromBody] CreateReservationRequest request)
    {
        try
        {
            var reservation = await _reservationService.CreateReservationAsync(request);
            return CreatedAtAction(nameof(GetReservationById), new { id = reservation.Id }, reservation);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating reservation");
            return StatusCode(500, new { message = "An error occurred while creating the reservation" });
        }
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> UpdateReservationStatus(Guid id, [FromBody] UpdateReservationRequest request)
    {
        try
        {
            return Ok(await _reservationService.UpdateReservationStatusAsync(id, request));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating reservation status for ID: {ReservationId}", id);
            return StatusCode(500, new { message = "An error occurred while updating the reservation" });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CancelReservation(Guid id)
    {
        try
        {
            await _reservationService.CancelReservationAsync(id);
            return Ok(new { message = "Reservation cancelled successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling reservation with ID: {ReservationId}", id);
            return StatusCode(500, new { message = "An error occurred while cancelling the reservation" });
        }
    }

    [HttpPost("process-expired")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ProcessExpiredReservations()
    {
        try
        {
            var processed = await _reservationService.ProcessExpiredReservationsAsync();
            return Ok(new { message = $"Processed {processed} expired reservations", processed });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing expired reservations");
            return StatusCode(500, new { message = "An error occurred while processing expired reservations" });
        }
    }
}