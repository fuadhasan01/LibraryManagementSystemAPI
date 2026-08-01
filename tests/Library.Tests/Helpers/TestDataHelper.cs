using Library.Domain.Entities;

namespace Library.Tests.Helpers;

public static class TestDataHelper
{
    public static User CreateTestUser(string email = "test@test.com", UserRole role = UserRole.Member)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = "hashedpassword",
            FirstName = "Test",
            LastName = "User",
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
    }

    public static Book CreateTestBook(string title = "Test Book", int totalCopies = 5)
    {
        return new Book
        {
            Id = Guid.NewGuid(),
            Title = title,
            Author = "Test Author",
            ISBN = "978-1234567890",
            Publisher = "Test Publisher",
            PublicationYear = 2023,
            Genre = "Technology",
            Description = "Test Description",
            TotalCopies = totalCopies,
            AvailableCopies = totalCopies,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
    }

    public static Member CreateTestMember(User user)
    {
        return new Member
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            MembershipNumber = GenerateMembershipNumber(),
            Phone = "+1234567890",
            Address = "123 Test St",
            MembershipDate = DateTime.UtcNow,
            MembershipExpiryDate = DateTime.UtcNow.AddYears(1),
            IsActive = true,
            OutstandingFines = 0,
            MaxBooksAllowed = 5,
            CurrentBorrowedCount = 0,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
    }

    public static Branch CreateTestBranch(string name = "Test Branch", string code = "TEST")
    {
        return new Branch
        {
            Id = Guid.NewGuid(),
            Name = name,
            Code = code,
            Address = "123 Test St",
            Phone = "+1-555-0101",
            Email = "test@branch.com",
            IsActive = true,
            OpeningTime = TimeSpan.FromHours(9),
            ClosingTime = TimeSpan.FromHours(17),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };
    }

    public static BorrowTransaction CreateTestBorrowTransaction(Book book, Member member, DateTime borrowDate)
    {
        return new BorrowTransaction
        {
            Id = Guid.NewGuid(),
            BookId = book.Id,
            MemberId = member.Id,
            BorrowDate = borrowDate,
            DueDate = borrowDate.AddDays(14),
            Status = BorrowStatus.Borrowed,
            CreatedAt = borrowDate
        };
    }

    public static Reservation CreateTestReservation(Book book, Member member)
    {
        return new Reservation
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
    }

    private static string GenerateMembershipNumber()
    {
        var prefix = "TEST";
        var year = DateTime.UtcNow.Year.ToString().Substring(2);
        var random = new Random().Next(10000, 99999).ToString();
        return $"{prefix}-{year}-{random}";
    }
}