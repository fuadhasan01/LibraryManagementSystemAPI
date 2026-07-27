using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Library.Domain.Common;

namespace Library.Domain.Entities
{
    public class Member : BaseEntity, IAuditableEntity
    {
        public Guid UserId { get; set; }
        public string MembershipNumber { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Address { get; set; }
        public DateTime MembershipDate { get; set; }
        public DateTime? MembershipExpiryDate { get; set; }
        public bool IsActive { get; set; }
        public decimal OutstandingFines { get; set; }
        public int MaxBooksAllowed { get; set; } = 5;
        public int CurrentBorrowedCount { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual ICollection<BorrowTransaction> BorrowTransactions { get; set; } = new List<BorrowTransaction>();
        public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
