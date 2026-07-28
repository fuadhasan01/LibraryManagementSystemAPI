using AutoMapper;
using Library.Application.DTOs.Borrow;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BorrowController : ControllerBase
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<BorrowTransaction> _borrowRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IRepository<Reservation> _reservationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<BorrowController> _logger;

    public BorrowController(
        IRepository<Book> bookRepository,
        IRepository<Member> memberRepository,
        IRepository<BorrowTransaction> borrowRepository,
        IRepository<User> userRepository,
        IRepository<Reservation> reservationRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BorrowController> logger)
    {
        _bookRepository = bookRepository;
        _memberRepository = memberRepository;
        _borrowRepository = borrowRepository;
        _userRepository = userRepository;
        _reservationRepository = reservationRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    [HttpPost("borrow")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> BorrowBook([FromBody] BorrowBookRequest request)
    {
        try
        {
            _logger.LogInformation("Processing borrow request - Book: {BookId}, Member: {MemberId}",
                request.BookId, request.MemberId);

            await _unitOfWork.BeginTransactionAsync();

            // Validate book exists and is available
            var book = await _bookRepository.GetByIdAsync(request.BookId);
            if (book == null)
                return NotFound(new { message = "Book not found" });

            if (book.AvailableCopies <= 0)
                return BadRequest(new { message = "Book is not available for borrowing" });

            // Validate member exists and can borrow
            var member = await _memberRepository.GetByIdAsync(request.MemberId);
            if (member == null)
                return NotFound(new { message = "Member not found" });

            if (!member.IsActive)
                return BadRequest(new { message = "Member account is inactive" });

            if (member.OutstandingFines > 0)
                return BadRequest(new { message = "Member has outstanding fines. Please clear fines before borrowing." });

            if (member.CurrentBorrowedCount >= member.MaxBooksAllowed)
                return BadRequest(new { message = $"Member has reached maximum borrowing limit of {member.MaxBooksAllowed} books" });

            // Create borrow transaction
            var transaction = new BorrowTransaction
            {
                Id = Guid.NewGuid(),
                BookId = request.BookId,
                MemberId = request.MemberId,
                BorrowDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(request.LoanPeriodDays),
                Status = BorrowStatus.Borrowed,
                Notes = request.Notes
            };

            await _borrowRepository.AddAsync(transaction);

            // Update book inventory
            book.AvailableCopies--;
            book.UpdatedAt = DateTime.UtcNow;
            await _bookRepository.UpdateAsync(book);

            // Update member borrowed count
            member.CurrentBorrowedCount++;
            member.UpdatedAt = DateTime.UtcNow;
            await _memberRepository.UpdateAsync(member);

            await _unitOfWork.CommitTransactionAsync();

            // Get user for member name
            var user = await _userRepository.GetByIdAsync(member.UserId);

            var dto = _mapper.Map<BorrowTransactionDto>(transaction);
            dto.BookTitle = book.Title;
            dto.BookAuthor = book.Author;
            dto.MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown";
            dto.MemberEmail = user?.Email ?? string.Empty;

            await FulfillReservation(request.BookId, request.MemberId);
            _logger.LogInformation("Book borrowed successfully - Transaction: {TransactionId}", transaction.Id);
            return Ok(new { message = "Book borrowed successfully", data = dto });
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error processing borrow request");
            return StatusCode(500, new { message = "An error occurred while processing the borrow request" });
        }
    }

    [HttpPost("return")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> ReturnBook([FromBody] ReturnBookRequest request)
    {
        try
        {
            _logger.LogInformation("Processing return request - Transaction: {TransactionId}", request.TransactionId);

            await _unitOfWork.BeginTransactionAsync();

            // Validate transaction exists
            var transaction = await _borrowRepository.GetByIdAsync(request.TransactionId);
            if (transaction == null)
                return NotFound(new { message = "Borrow transaction not found" });

            if (transaction.Status == BorrowStatus.Returned)
                return BadRequest(new { message = "Book has already been returned" });

            // Get book and member
            var book = await _bookRepository.GetByIdAsync(transaction.BookId);
            var member = await _memberRepository.GetByIdAsync(transaction.MemberId);

            if (book == null || member == null)
                return NotFound(new { message = "Book or member not found" });

            // Calculate fine if overdue
            var returnDate = DateTime.UtcNow;
            var fineAmount = 0m;

            if (returnDate > transaction.DueDate)
            {
                var daysOverdue = (returnDate - transaction.DueDate).Days;
                var finePerDay = 1.0m; // $1 per day
                fineAmount = daysOverdue * finePerDay;
            }

            // Update transaction
            transaction.ReturnDate = returnDate;
            transaction.Status = BorrowStatus.Returned;
            transaction.FineAmount = fineAmount;
            transaction.Notes = request.Notes ?? transaction.Notes;

            await _borrowRepository.UpdateAsync(transaction);

            // Update book inventory
            book.AvailableCopies++;
            book.UpdatedAt = DateTime.UtcNow;
            await _bookRepository.UpdateAsync(book);

            // Update member
            member.CurrentBorrowedCount--;
            if (fineAmount > 0)
                member.OutstandingFines += fineAmount;
            member.UpdatedAt = DateTime.UtcNow;
            await _memberRepository.UpdateAsync(member);

            await _unitOfWork.CommitTransactionAsync();

            // Get user for member name
            var user = await _userRepository.GetByIdAsync(member.UserId);

            var dto = _mapper.Map<BorrowTransactionDto>(transaction);
            dto.BookTitle = book.Title;
            dto.BookAuthor = book.Author;
            dto.MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown";
            dto.MemberEmail = user?.Email ?? string.Empty;

            _logger.LogInformation("Book returned successfully - Transaction: {TransactionId}", transaction.Id);
            return Ok(new
            {
                message = "Book returned successfully",
                fineAmount = fineAmount,
                data = dto
            });
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error processing return request");
            return StatusCode(500, new { message = "An error occurred while processing the return request" });
        }
    }

    [HttpGet("transactions")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetBorrowHistory([FromQuery] BorrowHistoryRequest request)
    {
        try
        {
            _logger.LogInformation("Getting borrow history with filters");

            var transactions = await _borrowRepository.GetPagedAsync(
                request.Page,
                request.PageSize);

            var transactionDtos = new List<BorrowTransactionDto>();

            foreach (var transaction in transactions)
            {
                var book = await _bookRepository.GetByIdAsync(transaction.BookId);
                var member = await _memberRepository.GetByIdAsync(transaction.MemberId);
                var user = member != null ? await _userRepository.GetByIdAsync(member.UserId) : null;

                var dto = _mapper.Map<BorrowTransactionDto>(transaction);
                dto.BookTitle = book?.Title ?? "Unknown";
                dto.BookAuthor = book?.Author ?? "Unknown";
                dto.MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown";
                dto.MemberEmail = user?.Email ?? string.Empty;

                transactionDtos.Add(dto);
            }

            var total = await _borrowRepository.CountAsync(t => true);

            return Ok(new
            {
                data = transactionDtos,
                page = request.Page,
                pageSize = request.PageSize,
                total
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting borrow history");
            return StatusCode(500, new { message = "An error occurred while retrieving borrow history" });
        }
    }

    [HttpGet("member/{memberId}")]
    [Authorize]
    public async Task<IActionResult> GetMemberBorrowHistory(Guid memberId)
    {
        try
        {
            var transactions = await _borrowRepository.FindAsync(
                t => t.MemberId == memberId);

            var member = await _memberRepository.GetByIdAsync(memberId);
            var user = member != null ? await _userRepository.GetByIdAsync(member.UserId) : null;

            var transactionDtos = new List<BorrowTransactionDto>();

            foreach (var transaction in transactions)
            {
                var book = await _bookRepository.GetByIdAsync(transaction.BookId);

                var dto = _mapper.Map<BorrowTransactionDto>(transaction);
                dto.BookTitle = book?.Title ?? "Unknown";
                dto.BookAuthor = book?.Author ?? "Unknown";
                dto.MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown";
                dto.MemberEmail = user?.Email ?? string.Empty;

                transactionDtos.Add(dto);
            }

            return Ok(transactionDtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting member borrow history for ID: {MemberId}", memberId);
            return StatusCode(500, new { message = "An error occurred while retrieving borrow history" });
        }
    }

    [HttpGet("current/{memberId}")]
    [Authorize]
    public async Task<IActionResult> GetCurrentBorrows(Guid memberId)
    {
        try
        {
            var transactions = await _borrowRepository.FindAsync(
                t => t.MemberId == memberId && t.Status == BorrowStatus.Borrowed);

            var member = await _memberRepository.GetByIdAsync(memberId);
            var user = member != null ? await _userRepository.GetByIdAsync(member.UserId) : null;

            var transactionDtos = new List<BorrowTransactionDto>();

            foreach (var transaction in transactions)
            {
                var book = await _bookRepository.GetByIdAsync(transaction.BookId);

                var dto = _mapper.Map<BorrowTransactionDto>(transaction);
                dto.BookTitle = book?.Title ?? "Unknown";
                dto.BookAuthor = book?.Author ?? "Unknown";
                dto.MemberName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown";
                dto.MemberEmail = user?.Email ?? string.Empty;

                // Check if overdue
                if (DateTime.UtcNow > transaction.DueDate && transaction.Status == BorrowStatus.Borrowed)
                {
                    transaction.Status = BorrowStatus.Overdue;
                    await _borrowRepository.UpdateAsync(transaction);
                }

                transactionDtos.Add(dto);
            }

            return Ok(transactionDtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting current borrows for member ID: {MemberId}", memberId);
            return StatusCode(500, new { message = "An error occurred while retrieving current borrows" });
        }
    }

    private async Task FulfillReservation(Guid bookId, Guid memberId)
    {
        var reservations = await _reservationRepository.FindAsync(
            r => r.BookId == bookId &&
                 r.Status == ReservationStatus.Active &&
                 r.MemberId == memberId);

        var reservation = reservations.FirstOrDefault();
        if (reservation != null)
        {
            reservation.Status = ReservationStatus.Fulfilled;
            reservation.UpdatedAt = DateTime.UtcNow;
            await _reservationRepository.UpdateAsync(reservation);
            await UpdateQueuePositions(bookId);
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
}