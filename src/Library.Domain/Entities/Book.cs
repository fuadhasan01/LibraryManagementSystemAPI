using Library.Domain.Common;

namespace Library.Domain.Entities;

public class Book : BaseEntity, IAuditableEntity
{
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string ISBN { get; set; } = string.Empty;
    public string? Publisher { get; set; }
    public int PublicationYear { get; set; }
    public string? Genre { get; set; }
    public string? Description { get; set; }
    public string? Language { get; set; }
    public int PageCount { get; set; }
    public string? Edition { get; set; }
    public decimal? Price { get; set; }

    // These fields are now managed by BranchInventory
    [Obsolete("Use BranchInventory.TotalCopies instead")]
    public int TotalCopies { get; set; }
    [Obsolete("Use BranchInventory.AvailableCopies instead")]
    public int AvailableCopies { get; set; }

    public string? Location { get; set; }
    public bool IsDigital { get; set; }
    public string? DigitalUrl { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    // Navigation properties
    public virtual ICollection<BorrowTransaction> BorrowTransactions { get; set; } = new List<BorrowTransaction>();
    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public virtual ICollection<BranchInventory> BranchInventory { get; set; } = new List<BranchInventory>();
}