using AutoMapper;
using Library.Application.DTOs.Reservation;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Library.API.Services;
public interface IReservationService
{
    Task<object> GetAllReservationsAsync(int page, int pageSize, Guid? bookId, Guid? memberId, ReservationStatus? status);
    Task<ReservationDto> GetReservationByIdAsync(Guid id);
    Task<object> GetReservationsForBookAsync(Guid bookId);
    Task<IEnumerable<ReservationDto>> GetReservationsForMemberAsync(Guid memberId);
    Task<ReservationDto> CreateReservationAsync(CreateReservationRequest request);
    Task<ReservationDto> UpdateReservationStatusAsync(Guid id, UpdateReservationRequest request);
    Task CancelReservationAsync(Guid id);
    Task<int> ProcessExpiredReservationsAsync();
}
public class ReservationService : IReservationService
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<Reservation> _reservationRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(
        IRepository<Book> bookRepository,
        IRepository<Member> memberRepository,
        IRepository<Reservation> reservationRepository,
        IRepository<User> userRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<ReservationService> logger)
    {
        _bookRepository = bookRepository;
        _memberRepository = memberRepository;
        _reservationRepository = reservationRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<object> GetAllReservationsAsync(int page, int pageSize, Guid? bookId, Guid? memberId, ReservationStatus? status)
    {
        var reservations = await _reservationRepository.GetPagedAsync(page, pageSize);

        if (bookId.HasValue)
            reservations = reservations.Where(r => r.BookId == bookId.Value);

        if (memberId.HasValue)
            reservations = reservations.Where(r => r.MemberId == memberId.Value);

        if (status.HasValue)
            reservations = reservations.Where(r => r.Status == status.Value);

        var reservationDtos = new List<ReservationDto>();

        foreach (var reservation in reservations)
            reservationDtos.Add(await MapToDtoAsync(reservation));

        return new
        {
            data = reservationDtos,
            page,
            pageSize,
            total = await _reservationRepository.CountAsync(r =>
                (!bookId.HasValue || r.BookId == bookId.Value) &&
                (!memberId.HasValue || r.MemberId == memberId.Value) &&
                (!status.HasValue || r.Status == status.Value))
        };
    }

    public async Task<ReservationDto> GetReservationByIdAsync(Guid id)
    {
        var reservation = await _reservationRepository.GetByIdAsync(id);

        if (reservation == null)
            throw new KeyNotFoundException("Reservation not found");

        return await MapToDtoAsync(reservation);
    }

    public async Task<object> GetReservationsForBookAsync(Guid bookId)
    {
        var reservations = await _reservationRepository.FindAsync(
            r => r.BookId == bookId && r.Status == ReservationStatus.Active);

        var book = await _bookRepository.GetByIdAsync(bookId);
        var reservationDtos = new List<ReservationDto>();

        foreach (var reservation in reservations.OrderBy(r => r.QueuePosition))
            reservationDtos.Add(await MapToDtoAsync(reservation));

        return new
        {
            bookId,
            bookTitle = book?.Title ?? "Unknown",
            queueLength = reservationDtos.Count,
            reservations = reservationDtos
        };
    }

    public async Task<IEnumerable<ReservationDto>> GetReservationsForMemberAsync(Guid memberId)
    {
        var reservations = await _reservationRepository.FindAsync(r => r.MemberId == memberId);
        var reservationDtos = new List<ReservationDto>();

        foreach (var reservation in reservations)
            reservationDtos.Add(await MapToDtoAsync(reservation));

        return reservationDtos;
    }

    public async Task<ReservationDto> CreateReservationAsync(CreateReservationRequest request)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync();

            var book = await _bookRepository.GetByIdAsync(request.BookId);
            if (book == null)
                throw new KeyNotFoundException("Book not found");

            var member = await _memberRepository.GetByIdAsync(request.MemberId);
            if (member == null)
                throw new KeyNotFoundException("Member not found");

            if (!member.IsActive)
                throw new InvalidOperationException("Member account is inactive");

            var existingReservations = await _reservationRepository.FindAsync(
                r => r.BookId == request.BookId &&
                     r.MemberId == request.MemberId &&
                     r.Status == ReservationStatus.Active);

            if (existingReservations.Any())
                throw new InvalidOperationException("Member already has an active reservation for this book");

            var activeReservations = await _reservationRepository.FindAsync(
                r => r.BookId == request.BookId && r.Status == ReservationStatus.Active);

            var reservation = new Reservation
            {
                Id = Guid.NewGuid(),
                BookId = request.BookId,
                MemberId = request.MemberId,
                ReservationDate = DateTime.UtcNow,
                ExpiryDate = DateTime.UtcNow.AddDays(request.HoldDays),
                Status = ReservationStatus.Active,
                QueuePosition = activeReservations.Count() + 1
            };

            await _reservationRepository.AddAsync(reservation);
            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation("Reservation created successfully with ID: {ReservationId}", reservation.Id);
            return await MapToDtoAsync(reservation);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<ReservationDto> UpdateReservationStatusAsync(Guid id, UpdateReservationRequest request)
    {
        var reservation = await _reservationRepository.GetByIdAsync(id);

        if (reservation == null)
            throw new KeyNotFoundException("Reservation not found");

        if (request.Status == ReservationStatus.Fulfilled)
        {
            var book = await _bookRepository.GetByIdAsync(reservation.BookId);

            if (book == null || book.AvailableCopies <= 0)
                throw new InvalidOperationException("Book is not available for fulfillment");
        }

        reservation.Status = request.Status;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _reservationRepository.UpdateAsync(reservation);

        if (request.Status is ReservationStatus.Cancelled or ReservationStatus.Expired)
            await UpdateQueuePositionsAsync(reservation.BookId);

        _logger.LogInformation("Reservation status updated - ID: {ReservationId}, Status: {Status}", id, request.Status);

        return await MapToDtoAsync(reservation);
    }

    public async Task CancelReservationAsync(Guid id)
    {
        var reservation = await _reservationRepository.GetByIdAsync(id);

        if (reservation == null)
            throw new KeyNotFoundException("Reservation not found");

        reservation.Status = ReservationStatus.Cancelled;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _reservationRepository.UpdateAsync(reservation);
        await UpdateQueuePositionsAsync(reservation.BookId);

        _logger.LogInformation("Reservation cancelled - ID: {ReservationId}", id);
    }

    public async Task<int> ProcessExpiredReservationsAsync()
    {
        var expiredReservations = await _reservationRepository.FindAsync(
            r => r.Status == ReservationStatus.Active && r.ExpiryDate < DateTime.UtcNow);

        foreach (var reservation in expiredReservations)
        {
            reservation.Status = ReservationStatus.Expired;
            reservation.UpdatedAt = DateTime.UtcNow;
            await _reservationRepository.UpdateAsync(reservation);
        }

        foreach (var bookId in expiredReservations.Select(r => r.BookId).Distinct())
            await UpdateQueuePositionsAsync(bookId);

        _logger.LogInformation("Processed {Count} expired reservations", expiredReservations.Count());

        return expiredReservations.Count();
    }

    private async Task UpdateQueuePositionsAsync(Guid bookId)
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

    private async Task<ReservationDto> MapToDtoAsync(Reservation reservation)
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