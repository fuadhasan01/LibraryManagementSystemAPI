using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Application.DTOs.Books
{
    public class BookDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string? Publisher { get; set; }
        public int PublicationYear { get; set; }
        public string? Genre { get; set; }
        public string? Description { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public string? Location { get; set; }
        public bool IsAvailable => AvailableCopies > 0;
    }

    public class CreateBookRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string? Publisher { get; set; }
        public int PublicationYear { get; set; }
        public string? Genre { get; set; }
        public string? Description { get; set; }
        public int TotalCopies { get; set; }
        public string? Location { get; set; }
    }

    public class UpdateBookRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string? Publisher { get; set; }
        public int PublicationYear { get; set; }
        public string? Genre { get; set; }
        public string? Description { get; set; }
        public int TotalCopies { get; set; }
        public string? Location { get; set; }
    }
}
