using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Library.Domain.Common;

namespace Library.Domain.Entities
{
    public class Reservation : BaseEntity
    {
        public Guid BookId { get; set; }
        public Guid MemberId { get; set; }
        public DateTime ReservationDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public ReservationStatus Status { get; set; }
        public int QueuePosition { get; set; }

        // Navigation properties
        public virtual Book Book { get; set; } = null!;
        public virtual Member Member { get; set; } = null!;
    }

    public enum ReservationStatus
    {
        Active,
        Fulfilled,
        Cancelled,
        Expired
    }
}
