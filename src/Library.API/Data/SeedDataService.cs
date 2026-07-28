using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.API.Data;

public class SeedDataService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SeedDataService> _logger;

    public SeedDataService(ApplicationDbContext context, ILogger<SeedDataService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAllDataAsync()
    {
        try
        {
            _logger.LogInformation("Starting database seeding...");

            await SeedUsersAsync();
            await SeedBranchesAsync();
            await SeedBooksAndInventoryAsync();
            await SeedSampleBorrowTransactionsAsync();
            await SeedSampleReservationsAsync();

            await _context.SaveChangesAsync();
            _logger.LogInformation("Database seeding completed successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
        }
    }

    private async Task SeedUsersAsync()
    {
        // Create admin user if not exists
        if (!await _context.Users.AnyAsync(u => u.Email == "admin@library.com"))
        {
            var adminUser = new User
            {
                Id = Guid.NewGuid(),
                Email = "admin@library.com",
                PasswordHash = "Admin@123", // In production, this should be hashed
                FirstName = "Admin",
                LastName = "User",
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            };
            await _context.Users.AddAsync(adminUser);
            _logger.LogInformation("Admin user created.");
        }

        // Create librarian user
        if (!await _context.Users.AnyAsync(u => u.Email == "librarian@library.com"))
        {
            var librarianUser = new User
            {
                Id = Guid.NewGuid(),
                Email = "librarian@library.com",
                PasswordHash = "Librarian@123",
                FirstName = "Librarian",
                LastName = "User",
                Role = UserRole.Librarian,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            };
            await _context.Users.AddAsync(librarianUser);
            _logger.LogInformation("Librarian user created.");
        }

        // Create sample member
        if (!await _context.Users.AnyAsync(u => u.Email == "member@library.com"))
        {
            var memberUser = new User
            {
                Id = Guid.NewGuid(),
                Email = "member@library.com",
                PasswordHash = "Member@123",
                FirstName = "John",
                LastName = "Doe",
                Role = UserRole.Member,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            };
            await _context.Users.AddAsync(memberUser);
            await _context.SaveChangesAsync();

            var member = new Member
            {
                Id = Guid.NewGuid(),
                UserId = memberUser.Id,
                MembershipNumber = GenerateMembershipNumber(),
                Phone = "+1234567890",
                Address = "123 Main St, City",
                MembershipDate = DateTime.UtcNow,
                MembershipExpiryDate = DateTime.UtcNow.AddYears(1),
                IsActive = true,
                OutstandingFines = 0,
                MaxBooksAllowed = 5,
                CurrentBorrowedCount = 0,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            };
            await _context.Members.AddAsync(member);
            _logger.LogInformation("Sample member created.");
        }
    }

    private async Task SeedBranchesAsync()
    {
        if (await _context.Branches.AnyAsync())
            return;

        var branches = new List<Branch>
        {
            new Branch
            {
                Id = Guid.NewGuid(),
                Name = "Main Library",
                Code = "MAIN",
                Address = "123 Main Street, Downtown",
                Phone = "+1-555-0101",
                Email = "main@library.com",
                IsActive = true,
                OpeningTime = TimeSpan.Parse("09:00"),
                ClosingTime = TimeSpan.Parse("18:00"),
                Description = "Main branch with largest collection and study rooms",
                Latitude = "40.7128",
                Longitude = "-74.0060",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            },
            new Branch
            {
                Id = Guid.NewGuid(),
                Name = "North Branch",
                Code = "NORTH",
                Address = "456 North Avenue, Uptown",
                Phone = "+1-555-0102",
                Email = "north@library.com",
                IsActive = true,
                OpeningTime = TimeSpan.Parse("10:00"),
                ClosingTime = TimeSpan.Parse("20:00"),
                Description = "North side branch with extended evening hours and children's section",
                Latitude = "40.7580",
                Longitude = "-73.9855",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            },
            new Branch
            {
                Id = Guid.NewGuid(),
                Name = "South Branch",
                Code = "SOUTH",
                Address = "789 South Boulevard, Downtown South",
                Phone = "+1-555-0103",
                Email = "south@library.com",
                IsActive = true,
                OpeningTime = TimeSpan.Parse("08:00"),
                ClosingTime = TimeSpan.Parse("17:00"),
                Description = "South branch with digital media lab and community center",
                Latitude = "40.7128",
                Longitude = "-74.0060",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            },
            new Branch
            {
                Id = Guid.NewGuid(),
                Name = "East Branch",
                Code = "EAST",
                Address = "101 East Street, Eastside",
                Phone = "+1-555-0104",
                Email = "east@library.com",
                IsActive = true,
                OpeningTime = TimeSpan.Parse("09:30"),
                ClosingTime = TimeSpan.Parse("19:30"),
                Description = "East branch with quiet study areas and computer lab",
                Latitude = "40.7128",
                Longitude = "-74.0060",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            }
        };

        await _context.Branches.AddRangeAsync(branches);
        _logger.LogInformation("{Count} branches created.", branches.Count);
    }

    private async Task SeedBooksAndInventoryAsync()
    {
        var branches = await _context.Branches.ToListAsync();
        if (!branches.Any())
        {
            _logger.LogWarning("No branches found. Skipping book seeding.");
            return;
        }

        var sampleBooks = GetSampleBooks();

        foreach (var bookData in sampleBooks)
        {
            if (await _context.Books.AnyAsync(b => b.ISBN == bookData.ISBN))
                continue;

            var book = new Book
            {
                Id = Guid.NewGuid(),
                Title = bookData.Title,
                Author = bookData.Author,
                ISBN = bookData.ISBN,
                Publisher = bookData.Publisher,
                PublicationYear = bookData.Year,
                Genre = bookData.Genre,
                Description = bookData.Description,
                Language = "English",
                PageCount = bookData.Pages,
                Edition = bookData.Edition,
                Price = bookData.Price,
                IsDigital = false,
                TotalCopies = 0,
                AvailableCopies = 0,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "System"
            };

            await _context.Books.AddAsync(book);
            await _context.SaveChangesAsync();

            // Add inventory for each branch
            await AddInventoryForBook(book.Id, branches);

            _logger.LogInformation("Book '{Title}' created with inventory.", bookData.Title);
        }
    }

    private async Task AddInventoryForBook(Guid bookId, List<Branch> branches)
    {
        var random = new Random();
        var branchInventoryItems = new List<BranchInventory>();
        var totalCopies = 0;
        var availableCopies = 0;

        foreach (var branch in branches)
        {
            var copiesForBranch = branch.Code switch
            {
                "MAIN" => random.Next(3, 6),
                "NORTH" => random.Next(2, 4),
                "SOUTH" => random.Next(2, 4),
                "EAST" => random.Next(1, 3),
                _ => random.Next(1, 3)
            };

            copiesForBranch = Math.Max(1, copiesForBranch);

            var branchInventory = new BranchInventory
            {
                Id = Guid.NewGuid(),
                BranchId = branch.Id,
                BookId = bookId,
                TotalCopies = copiesForBranch,
                AvailableCopies = copiesForBranch,
                ReservedCopies = 0,
                LocationInBranch = $"Shelf-{branch.Code}-{random.Next(1, 10)}",
                LastInventoryCheck = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };

            branchInventoryItems.Add(branchInventory);
            totalCopies += copiesForBranch;
            availableCopies += copiesForBranch;
        }

        await _context.BranchInventory.AddRangeAsync(branchInventoryItems);

        // Update book aggregate
        var book = await _context.Books.FindAsync(bookId);
        if (book != null)
        {
            book.TotalCopies = totalCopies;
            book.AvailableCopies = availableCopies;
            _context.Books.Update(book);
        }
    }

    private async Task SeedSampleBorrowTransactionsAsync()
    {
        if (await _context.BorrowTransactions.AnyAsync())
            return;

        var member = await _context.Members.FirstOrDefaultAsync();
        if (member == null)
        {
            _logger.LogWarning("No members found. Skipping borrow transactions.");
            return;
        }

        var bookWithInventory = await _context.BranchInventory
            .Where(bi => bi.AvailableCopies > 0)
            .Select(bi => bi.Book)
            .FirstOrDefaultAsync();

        if (bookWithInventory == null)
        {
            _logger.LogWarning("No books with available inventory found. Skipping borrow transactions.");
            return;
        }

        var inventory = await _context.BranchInventory
            .FirstOrDefaultAsync(bi => bi.BookId == bookWithInventory.Id && bi.AvailableCopies > 0);

        if (inventory != null)
        {
            var borrowTransaction = new BorrowTransaction
            {
                Id = Guid.NewGuid(),
                BookId = bookWithInventory.Id,
                MemberId = member.Id,
                BorrowDate = DateTime.UtcNow.AddDays(-10),
                DueDate = DateTime.UtcNow.AddDays(4),
                Status = BorrowStatus.Borrowed,
                Notes = "Sample borrow transaction"
            };

            await _context.BorrowTransactions.AddAsync(borrowTransaction);

            // Update inventory
            inventory.AvailableCopies--;
            _context.BranchInventory.Update(inventory);

            // Update member
            member.CurrentBorrowedCount = 1;
            _context.Members.Update(member);

            // Update book aggregate
            bookWithInventory.AvailableCopies--;
            _context.Books.Update(bookWithInventory);

            _logger.LogInformation("Sample borrow transaction created.");
        }
    }

    private async Task SeedSampleReservationsAsync()
    {
        if (await _context.Reservations.AnyAsync())
            return;

        var member = await _context.Members.FirstOrDefaultAsync();
        if (member == null)
        {
            _logger.LogWarning("No members found. Skipping reservations.");
            return;
        }

        var book = await _context.Books
            .Where(b => !_context.Reservations.Any(r => r.BookId == b.Id))
            .FirstOrDefaultAsync();

        if (book != null)
        {
            var reservation = new Reservation
            {
                Id = Guid.NewGuid(),
                BookId = book.Id,
                MemberId = member.Id,
                ReservationDate = DateTime.UtcNow,
                ExpiryDate = DateTime.UtcNow.AddDays(7),
                Status = ReservationStatus.Active,
                QueuePosition = 1,
                CreatedAt = DateTime.UtcNow
            };

            await _context.Reservations.AddAsync(reservation);
            _logger.LogInformation("Sample reservation created.");
        }
    }

    private List<SampleBookData> GetSampleBooks()
    {
        return new List<SampleBookData>
        {
            new SampleBookData
            {
                Title = "Clean Code: A Handbook of Agile Software Craftsmanship",
                Author = "Robert C. Martin",
                ISBN = "978-0132350884",
                Publisher = "Prentice Hall",
                Year = 2008,
                Genre = "Software Development",
                Description = "Even bad code can function. But if code isn't clean, it can bring a development organization to its knees.",
                Pages = 464,
                Edition = "1st",
                Price = 45.99m
            },
            new SampleBookData
            {
                Title = "Domain-Driven Design: Tackling Complexity in the Heart of Software",
                Author = "Eric Evans",
                ISBN = "978-0321125217",
                Publisher = "Addison-Wesley",
                Year = 2003,
                Genre = "Software Design",
                Description = "Tackling Complexity in the Heart of Software",
                Pages = 560,
                Edition = "1st",
                Price = 54.99m
            },
            new SampleBookData
            {
                Title = "Design Patterns: Elements of Reusable Object-Oriented Software",
                Author = "Erich Gamma",
                ISBN = "978-0201633610",
                Publisher = "Addison-Wesley",
                Year = 1994,
                Genre = "Software Architecture",
                Description = "Capturing a wealth of experience about the design of object-oriented software",
                Pages = 416,
                Edition = "1st",
                Price = 49.99m
            },
            new SampleBookData
            {
                Title = "Refactoring: Improving the Design of Existing Code",
                Author = "Martin Fowler",
                ISBN = "978-0201485677",
                Publisher = "Addison-Wesley",
                Year = 1999,
                Genre = "Software Development",
                Description = "Refactoring is about improving the design of existing code",
                Pages = 464,
                Edition = "2nd",
                Price = 39.99m
            },
            new SampleBookData
            {
                Title = "The Pragmatic Programmer: Your Journey to Mastery",
                Author = "David Thomas",
                ISBN = "978-0201616224",
                Publisher = "Addison-Wesley",
                Year = 1999,
                Genre = "Software Development",
                Description = "A practical guide to becoming a better programmer",
                Pages = 352,
                Edition = "2nd",
                Price = 44.99m
            },
            new SampleBookData
            {
                Title = "Introduction to Algorithms",
                Author = "Thomas H. Cormen",
                ISBN = "978-0262033848",
                Publisher = "MIT Press",
                Year = 2009,
                Genre = "Computer Science",
                Description = "Comprehensive introduction to algorithms",
                Pages = 1312,
                Edition = "3rd",
                Price = 89.99m
            },
            new SampleBookData
            {
                Title = "The Art of Computer Programming",
                Author = "Donald E. Knuth",
                ISBN = "978-0321751041",
                Publisher = "Addison-Wesley",
                Year = 1997,
                Genre = "Computer Science",
                Description = "Fundamental algorithms and data structures",
                Pages = 800,
                Edition = "3rd",
                Price = 99.99m
            },
            new SampleBookData
            {
                Title = "JavaScript: The Good Parts",
                Author = "Douglas Crockford",
                ISBN = "978-0596517748",
                Publisher = "O'Reilly Media",
                Year = 2008,
                Genre = "Web Development",
                Description = "A concise guide to the best parts of JavaScript",
                Pages = 176,
                Edition = "1st",
                Price = 29.99m
            },
            new SampleBookData
            {
                Title = "Effective Java",
                Author = "Joshua Bloch",
                ISBN = "978-0321356680",
                Publisher = "Addison-Wesley",
                Year = 2008,
                Genre = "Java Programming",
                Description = "Best practices for Java programming",
                Pages = 416,
                Edition = "2nd",
                Price = 49.99m
            },
            new SampleBookData
            {
                Title = "Structure and Interpretation of Computer Programs",
                Author = "Harold Abelson",
                ISBN = "978-0262510875",
                Publisher = "MIT Press",
                Year = 1996,
                Genre = "Computer Science",
                Description = "Classic text on computer programming",
                Pages = 657,
                Edition = "2nd",
                Price = 69.99m
            }
        };
    }

    private string GenerateMembershipNumber()
    {
        var prefix = "LIB";
        var year = DateTime.UtcNow.Year.ToString().Substring(2);
        var random = new Random().Next(10000, 99999).ToString();
        return $"{prefix}-{year}-{random}";
    }

    private class SampleBookData
    {
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public string Publisher { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Genre { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Pages { get; set; }
        public string Edition { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}