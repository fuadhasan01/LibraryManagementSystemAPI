namespace Library.Application.DTOs.Branches;

public class BranchDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string OpeningTime { get; set; } = string.Empty;
    public string ClosingTime { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Latitude { get; set; }
    public string? Longitude { get; set; }
    public int TotalBooks { get; set; }
    public int TotalMembers { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateBranchRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string OpeningTime { get; set; } = "09:00";
    public string ClosingTime { get; set; } = "18:00";
    public string? Description { get; set; }
    public string? Latitude { get; set; }
    public string? Longitude { get; set; }
}

public class UpdateBranchRequest
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string OpeningTime { get; set; } = string.Empty;
    public string ClosingTime { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Latitude { get; set; }
    public string? Longitude { get; set; }
}

public class BranchInventoryDto
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public Guid BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string BookAuthor { get; set; } = string.Empty;
    public string BookISBN { get; set; } = string.Empty;
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int ReservedCopies { get; set; }
    public int BorrowedCopies => TotalCopies - AvailableCopies - ReservedCopies;
    public string? LocationInBranch { get; set; }
    public bool IsAvailable => AvailableCopies > 0;
    public DateTime LastInventoryCheck { get; set; }
}

public class UpdateBranchInventoryRequest
{
    public Guid BranchId { get; set; }
    public Guid BookId { get; set; }
    public int TotalCopies { get; set; }
    public string? LocationInBranch { get; set; }
}