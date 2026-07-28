using Library.Domain.Entities;

namespace Library.Application.DTOs.Reservation;

public class ReservationDto
{
    public Guid Id { get; set; }
    public Guid BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string BookAuthor { get; set; } = string.Empty;
    public Guid MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string MemberEmail { get; set; } = string.Empty;
    public DateTime ReservationDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    public ReservationStatus Status { get; set; }
    public string StatusDisplay => Status.ToString();
    public int QueuePosition { get; set; }
    public bool IsExpired => DateTime.UtcNow > ExpiryDate;
    public int DaysUntilExpiry => (ExpiryDate - DateTime.UtcNow).Days;
}

public class CreateReservationRequest
{
    public Guid BookId { get; set; }
    public Guid MemberId { get; set; }
    public int HoldDays { get; set; } = 7;
}

public class UpdateReservationRequest
{
    public ReservationStatus Status { get; set; }
}