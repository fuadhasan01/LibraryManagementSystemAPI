using Library.Domain.Common;

namespace Library.Domain.Entities;

public class Branch : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public TimeSpan OpeningTime { get; set; }
    public TimeSpan ClosingTime { get; set; }
    public string? Description { get; set; }
    public string? Latitude { get; set; }
    public string? Longitude { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    // Navigation properties
    public virtual ICollection<Book> Books { get; set; } = new List<Book>();
    public virtual ICollection<Member> Members { get; set; } = new List<Member>();
    public virtual ICollection<BranchInventory> Inventory { get; set; } = new List<BranchInventory>();
}