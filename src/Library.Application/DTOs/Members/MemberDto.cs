namespace Library.Application.DTOs.Members;

public class MemberDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string MembershipNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public DateTime MembershipDate { get; set; }
    public DateTime? MembershipExpiryDate { get; set; }
    public bool IsActive { get; set; }
    public decimal OutstandingFines { get; set; }
    public int MaxBooksAllowed { get; set; }
    public int CurrentBorrowedCount { get; set; }
    public bool CanBorrow => IsActive && CurrentBorrowedCount < MaxBooksAllowed && OutstandingFines == 0;
}

public class CreateMemberRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public int MaxBooksAllowed { get; set; } = 5;
}

public class UpdateMemberRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public int MaxBooksAllowed { get; set; }
}