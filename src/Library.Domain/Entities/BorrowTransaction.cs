using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Library.Domain.Common;

namespace Library.Domain.Entities
{
    public class BorrowTransaction : BaseEntity
    {
        public Guid BookId { get; set; }
        public Guid MemberId { get; set; }
        public DateTime BorrowDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public BorrowStatus Status { get; set; }
        public decimal? FineAmount { get; set; }
        public string? Notes { get; set; }

        // Navigation properties
        public virtual Book Book { get; set; } = null!;
        public virtual Member Member { get; set; } = null!;
    }

    public enum BorrowStatus
    {
        Borrowed,
        Returned,
        Overdue,
        Lost
    }
}
