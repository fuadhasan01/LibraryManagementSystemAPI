using Library.Domain.Common;

namespace Library.Domain.Entities;

public class BranchInventory : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid BookId { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int ReservedCopies { get; set; }
    public string? LocationInBranch { get; set; }
    public DateTime LastInventoryCheck { get; set; }

    // Navigation properties
    public virtual Branch Branch { get; set; } = null!;
    public virtual Book Book { get; set; } = null!;
}