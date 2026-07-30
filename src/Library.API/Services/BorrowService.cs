using AutoMapper;
using Library.Application.DTOs.Borrow;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Library.API.Services;

public interface IBorrowService
{
    Task<BorrowTransactionDto> BorrowBookAsync(
        BorrowBookRequest request);

    Task<(BorrowTransactionDto Data, decimal FineAmount)> ReturnBookAsync(
        ReturnBookRequest request);

    Task<(IEnumerable<BorrowTransactionDto> Data, int Total)> GetBorrowHistoryAsync(
        BorrowHistoryRequest request);

    Task<IEnumerable<BorrowTransactionDto>> GetMemberBorrowHistoryAsync(
        Guid memberId);

    Task<IEnumerable<BorrowTransactionDto>> GetCurrentBorrowsAsync(
        Guid memberId);
}

public class BorrowService : IBorrowService
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<BorrowTransaction> _borrowRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IRepository<Reservation> _reservationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<BorrowService> _logger;

    public BorrowService(
        IRepository<Book> bookRepository,
        IRepository<Member> memberRepository,
        IRepository<BorrowTransaction> borrowRepository,
        IRepository<User> userRepository,
        IRepository<Reservation> reservationRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<BorrowService> logger)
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

    public async Task<BorrowTransactionDto> BorrowBookAsync(
        BorrowBookRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Processing borrow request - Book: {BookId}, Member: {MemberId}",
                request.BookId,
                request.MemberId);

            await _unitOfWork.BeginTransactionAsync();

            // Validate book
            var book = await _bookRepository.GetByIdAsync(request.BookId);

            if (book == null)
                throw new KeyNotFoundException("Book not found");

            if (book.AvailableCopies <= 0)
                throw new InvalidOperationException(
                    "Book is not available for borrowing");

            // Validate member
            var member = await _memberRepository.GetByIdAsync(
                request.MemberId);

            if (member == null)
                throw new KeyNotFoundException("Member not found");

            if (!member.IsActive)
                throw new InvalidOperationException(
                    "Member account is inactive");

            if (member.OutstandingFines > 0)
                throw new InvalidOperationException(
                    "Member has outstanding fines. Please clear fines before borrowing.");

            if (member.CurrentBorrowedCount >= member.MaxBooksAllowed)
                throw new InvalidOperationException(
                    $"Member has reached maximum borrowing limit of {member.MaxBooksAllowed} books");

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

            // Fulfill reservation after successful borrow
            await FulfillReservation(
                request.BookId,
                request.MemberId);

            _logger.LogInformation(
                "Book borrowed successfully - Transaction: {TransactionId}",
                transaction.Id);

            return await MapToDtoAsync(
                transaction,
                book,
                member);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();

            _logger.LogError(
                ex,
                "Error processing borrow request");

            throw;
        }
    }

    public async Task<(BorrowTransactionDto Data, decimal FineAmount)> ReturnBookAsync(
        ReturnBookRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Processing return request - Transaction: {TransactionId}",
                request.TransactionId);

            await _unitOfWork.BeginTransactionAsync();

            // Validate transaction
            var transaction = await _borrowRepository.GetByIdAsync(
                request.TransactionId);

            if (transaction == null)
                throw new KeyNotFoundException(
                    "Borrow transaction not found");

            if (transaction.Status == BorrowStatus.Returned)
                throw new InvalidOperationException(
                    "Book has already been returned");

            // Get book and member
            var book = await _bookRepository.GetByIdAsync(
                transaction.BookId);

            var member = await _memberRepository.GetByIdAsync(
                transaction.MemberId);

            if (book == null || member == null)
                throw new KeyNotFoundException(
                    "Book or member not found");

            // Calculate fine
            var returnDate = DateTime.UtcNow;
            var fineAmount = CalculateFine(
                returnDate,
                transaction.DueDate);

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

            _logger.LogInformation(
                "Book returned successfully - Transaction: {TransactionId}",
                transaction.Id);

            var dto = await MapToDtoAsync(
                transaction,
                book,
                member);

            return (dto, fineAmount);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();

            _logger.LogError(
                ex,
                "Error processing return request");

            throw;
        }
    }

    public async Task<(IEnumerable<BorrowTransactionDto> Data, int Total)> GetBorrowHistoryAsync(
        BorrowHistoryRequest request)
    {
        _logger.LogInformation(
            "Getting borrow history with filters");

        var transactions = await _borrowRepository.GetPagedAsync(
            request.Page,
            request.PageSize);

        var transactionDtos = new List<BorrowTransactionDto>();

        foreach (var transaction in transactions)
        {
            var dto = await MapToDtoAsync(transaction);

            transactionDtos.Add(dto);
        }

        var total = await _borrowRepository.CountAsync(
            t => true);

        return (transactionDtos, total);
    }

    public async Task<IEnumerable<BorrowTransactionDto>> GetMemberBorrowHistoryAsync(
        Guid memberId)
    {
        var transactions = await _borrowRepository.FindAsync(
            t => t.MemberId == memberId);

        var transactionDtos = new List<BorrowTransactionDto>();

        foreach (var transaction in transactions)
        {
            var dto = await MapToDtoAsync(transaction);

            transactionDtos.Add(dto);
        }

        return transactionDtos;
    }

    public async Task<IEnumerable<BorrowTransactionDto>> GetCurrentBorrowsAsync(
        Guid memberId)
    {
        var transactions = await _borrowRepository.FindAsync(
            t => t.MemberId == memberId &&
                 t.Status == BorrowStatus.Borrowed);

        var transactionDtos = new List<BorrowTransactionDto>();

        foreach (var transaction in transactions)
        {
            // Update overdue status
            if (DateTime.UtcNow > transaction.DueDate &&
                transaction.Status == BorrowStatus.Borrowed)
            {
                transaction.Status = BorrowStatus.Overdue;

                await _borrowRepository.UpdateAsync(transaction);
            }

            var dto = await MapToDtoAsync(transaction);

            transactionDtos.Add(dto);
        }

        return transactionDtos;
    }

    private async Task<BorrowTransactionDto> MapToDtoAsync(
        BorrowTransaction transaction,
        Book? book = null,
        Member? member = null)
    {
        book ??= await _bookRepository.GetByIdAsync(
            transaction.BookId);

        member ??= await _memberRepository.GetByIdAsync(
            transaction.MemberId);

        User? user = null;

        if (member != null)
        {
            user = await _userRepository.GetByIdAsync(
                member.UserId);
        }

        var dto = _mapper.Map<BorrowTransactionDto>(
            transaction);

        dto.BookTitle = book?.Title ?? "Unknown";
        dto.BookAuthor = book?.Author ?? "Unknown";
        dto.MemberName = user != null
            ? $"{user.FirstName} {user.LastName}"
            : "Unknown";
        dto.MemberEmail = user?.Email ?? string.Empty;

        return dto;
    }

    private decimal CalculateFine(
        DateTime returnDate,
        DateTime dueDate)
    {
        if (returnDate <= dueDate)
            return 0;

        var daysOverdue = (returnDate - dueDate).Days;

        const decimal finePerDay = 1.0m;

        return daysOverdue * finePerDay;
    }

    private async Task FulfillReservation(
        Guid bookId,
        Guid memberId)
    {
        var reservations = await _reservationRepository.FindAsync(
            r => r.BookId == bookId &&
                 r.Status == ReservationStatus.Active &&
                 r.MemberId == memberId);

        var reservation = reservations.FirstOrDefault();

        if (reservation == null)
            return;

        reservation.Status = ReservationStatus.Fulfilled;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _reservationRepository.UpdateAsync(
            reservation);

        await UpdateQueuePositions(bookId);
    }

    private async Task UpdateQueuePositions(
        Guid bookId)
    {
        var activeReservations =
            await _reservationRepository.FindAsync(
                r => r.BookId == bookId &&
                     r.Status == ReservationStatus.Active);

        var position = 1;

        foreach (var reservation in activeReservations
                     .OrderBy(r => r.ReservationDate))
        {
            reservation.QueuePosition = position++;

            await _reservationRepository.UpdateAsync(
                reservation);
        }
    }
}