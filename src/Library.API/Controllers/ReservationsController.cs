using AutoMapper;
using Library.Application.DTOs.Reservation;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReservationsController : ControllerBase
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<Reservation> _reservationRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<ReservationsController> _logger;

    public ReservationsController(
        IRepository<Book> bookRepository,
        IRepository<Member> memberRepository,
        IRepository<Reservation> reservationRepository,
        IRepository<User> userRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<ReservationsController> logger)
    {
        _bookRepository = bookRepository;
        _memberRepository = memberRepository;
        _reservationRepository = reservationRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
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
            _logger.LogInformation("Getting reservations with filters");

            var reservations = await _reservationRepository.GetPagedAsync(page, pageSize);
            var reservationDtos = new List<ReservationDto>();

            foreach (var reservation in reservations)
            {
                var dto = await MapReservationToDto(reservation);
                reservationDtos.Add(dto);
            }

            var total = await _reservationRepository.CountAsync(r => true);

            return Ok(new
            {
                data = reservationDtos,
                page,
                pageSize,
                total
            });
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
            var reservation = await _reservationRepository.GetByIdAsync(id);
            if (reservation == null)
                return NotFound(new { message = "Reservation not found" });

            var dto = await MapReservationToDto(reservation);
            return Ok(dto);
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
            var reservations = await _reservationRepository.FindAsync(
                r => r.BookId == bookId && r.Status == ReservationStatus.Active);

            var book = await _bookRepository.GetByIdAsync(bookId);
            var reservationDtos = new List<ReservationDto>();

            foreach (var reservation in reservations)
            {
                var dto = await MapReservationToDto(reservation);
                reservationDtos.Add(dto);
            }

            return Ok(new
            {
                bookId,
                bookTitle = book?.Title ?? "Unknown",
                queueLength = reservationDtos.Count,
                reservations = reservationDtos.OrderBy(r => r.QueuePosition)
            });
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
            var reservations = await _reservationRepository.FindAsync(
                r => r.MemberId == memberId);

            var reservationDtos = new List<ReservationDto>();

            foreach (var reservation in reservations)
            {
                var dto = await MapReservationToDto(reservation);
                reservationDtos.Add(dto);
            }

            return Ok(reservationDtos);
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
            _logger.LogInformation("Creating reservation - Book: {BookId}, Member: {MemberId}",
                request.BookId, request.MemberId);

            await _unitOfWork.BeginTransactionAsync();

            // Validate book exists
            var book = await _bookRepository.GetByIdAsync(request.BookId);
            if (book == null)
                return NotFound(new { message = "Book not found" });

            // Validate member exists and is active
            var member = await _memberRepository.GetByIdAsync(request.MemberId);
            if (member == null)
                return NotFound(new { message = "Member not found" });

            if (!member.IsActive)
                return BadRequest(new { message = "Member account is inactive" });

            // Check if member already has an active reservation for this book
            var existingReservations = await _reservationRepository.FindAsync(
                r => r.BookId == request.BookId &&
                     r.MemberId == request.MemberId &&
                     r.Status == ReservationStatus.Active);

            if (existingReservations.Any())
                return Conflict(new { message = "Member already has an active reservation for this book" });

            // Calculate queue position
            var activeReservations = await _reservationRepository.FindAsync(
                r => r.BookId == request.BookId && r.Status == ReservationStatus.Active);

            var queuePosition = activeReservations.Count() + 1;

            // Create reservation
            var reservation = new Reservation
            {
                Id = Guid.NewGuid(),
                BookId = request.BookId,
                MemberId = request.MemberId,
                ReservationDate = DateTime.UtcNow,
                ExpiryDate = DateTime.UtcNow.AddDays(request.HoldDays),
                Status = ReservationStatus.Active,
                QueuePosition = queuePosition
            };

            await _reservationRepository.AddAsync(reservation);
            await _unitOfWork.CommitTransactionAsync();

            var dto = await MapReservationToDto(reservation);

            _logger.LogInformation("Reservation created successfully with ID: {ReservationId}", reservation.Id);
            return CreatedAtAction(nameof(GetReservationById), new { id = reservation.Id }, dto);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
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
            var reservation = await _reservationRepository.GetByIdAsync(id);
            if (reservation == null)
                return NotFound(new { message = "Reservation not found" });

            // If fulfilling reservation, check if book is available
            if (request.Status == ReservationStatus.Fulfilled)
            {
                var book = await _bookRepository.GetByIdAsync(reservation.BookId);
                if (book == null || book.AvailableCopies <= 0)
                    return BadRequest(new { message = "Book is not available for fulfillment" });
            }

            reservation.Status = request.Status;
            reservation.UpdatedAt = DateTime.UtcNow;
            await _reservationRepository.UpdateAsync(reservation);

            // If cancelled or expired, update queue positions
            if (request.Status == ReservationStatus.Cancelled || request.Status == ReservationStatus.Expired)
            {
                await UpdateQueuePositions(reservation.BookId);
            }

            _logger.LogInformation("Reservation status updated - ID: {ReservationId}, Status: {Status}",
                id, request.Status);

            var dto = await MapReservationToDto(reservation);
            return Ok(dto);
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
            var reservation = await _reservationRepository.GetByIdAsync(id);
            if (reservation == null)
                return NotFound(new { message = "Reservation not found" });

            reservation.Status = ReservationStatus.Cancelled;
            reservation.UpdatedAt = DateTime.UtcNow;
            await _reservationRepository.UpdateAsync(reservation);

            await UpdateQueuePositions(reservation.BookId);

            _logger.LogInformation("Reservation cancelled - ID: {ReservationId}", id);
            return Ok(new { message = "Reservation cancelled successfully" });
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
            _logger.LogInformation("Processing expired reservations");

            var expiredReservations = await _reservationRepository.FindAsync(
                r => r.Status == ReservationStatus.Active && r.ExpiryDate < DateTime.UtcNow);

            var processed = 0;

            foreach (var reservation in expiredReservations)
            {
                reservation.Status = ReservationStatus.Expired;
                reservation.UpdatedAt = DateTime.UtcNow;
                await _reservationRepository.UpdateAsync(reservation);
                processed++;
            }

            // Update queue positions for affected books
            var bookIds = expiredReservations.Select(r => r.BookId).Distinct();
            foreach (var bookId in bookIds)
            {
                await UpdateQueuePositions(bookId);
            }

            _logger.LogInformation("Processed {Count} expired reservations", processed);
            return Ok(new
            {
                message = $"Processed {processed} expired reservations",
                processed
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing expired reservations");
            return StatusCode(500, new { message = "An error occurred while processing expired reservations" });
        }
    }

    private async Task UpdateQueuePositions(Guid bookId)
    {
        var activeReservations = await _reservationRepository.FindAsync(
            r => r.BookId == bookId && r.Status == ReservationStatus.Active);

        var position = 1;
        foreach (var reservation in activeReservations.OrderBy(r => r.ReservationDate))
        {
            reservation.QueuePosition = position++;
            await _reservationRepository.UpdateAsync(reservation);
        }
    }

    private async Task<ReservationDto> MapReservationToDto(Reservation reservation)
    {
        var book = await _bookRepository.GetByIdAsync(reservation.BookId);
        var member = await _memberRepository.GetByIdAsync(reservation.MemberId);
        var user = member != null ? await _userRepository.GetByIdAsync(member.UserId) : null;

        var dto = _mapper.Map<ReservationDto>(reservation);
        dto.BookTitle = book?.Title ?? "Unknown";
        dto.BookAuthor = book?.Author ?? "Unknown";
        dto.MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown";
        dto.MemberEmail = user?.Email ?? string.Empty;

        return dto;
    }
}