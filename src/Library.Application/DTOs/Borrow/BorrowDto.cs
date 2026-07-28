using Library.Domain.Entities;

namespace Library.Application.DTOs.Borrow;

public class BorrowTransactionDto
{
    public Guid Id { get; set; }
    public Guid BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string BookAuthor { get; set; } = string.Empty;
    public Guid MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string MemberEmail { get; set; } = string.Empty;
    public DateTime BorrowDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public BorrowStatus Status { get; set; }
    public string StatusDisplay => Status.ToString();
    public decimal? FineAmount { get; set; }
    public string? Notes { get; set; }
    public bool IsOverdue => Status == BorrowStatus.Overdue;
    public int DaysOverdue => IsOverdue ? (DateTime.UtcNow - DueDate).Days : 0;
}

public class BorrowBookRequest
{
    public Guid BookId { get; set; }
    public Guid MemberId { get; set; }
    public int LoanPeriodDays { get; set; } = 14;
    public string? Notes { get; set; }
}

public class ReturnBookRequest
{
    public Guid TransactionId { get; set; }
    public string? Notes { get; set; }
}

public class BorrowHistoryRequest
{
    public Guid? MemberId { get; set; }
    public Guid? BookId { get; set; }
    public BorrowStatus? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}