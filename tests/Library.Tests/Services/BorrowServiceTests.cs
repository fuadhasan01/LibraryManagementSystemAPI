using AutoMapper;
using Library.API.Services;
using Library.Application.DTOs.Borrow;
using Library.Application.Interfaces;
using Library.Application.Mappings;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Tests.Helpers;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Library.Tests.Services;

public class BorrowServiceTests
{
    private readonly Mock<IRepository<Book>> _bookRepoMock;
    private readonly Mock<IRepository<Member>> _memberRepoMock;
    private readonly Mock<IRepository<BorrowTransaction>> _borrowRepoMock;
    private readonly Mock<IRepository<User>> _userRepoMock;
    private readonly Mock<IRepository<Reservation>> _reservationRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly IMapper _mapper;
    private readonly BorrowService _service;

    public BorrowServiceTests()
    {
        _bookRepoMock = new Mock<IRepository<Book>>();
        _memberRepoMock = new Mock<IRepository<Member>>();
        _borrowRepoMock = new Mock<IRepository<BorrowTransaction>>();
        _userRepoMock = new Mock<IRepository<User>>();
        _reservationRepoMock = new Mock<IRepository<Reservation>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        var loggerMock = new Mock<ILogger<BorrowService>>();

        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();

        _service = new BorrowService(
            _bookRepoMock.Object,
            _memberRepoMock.Object,
            _borrowRepoMock.Object,
            _userRepoMock.Object,
            _reservationRepoMock.Object,
            _unitOfWorkMock.Object,
            _mapper,
            loggerMock.Object);
    }

    [Fact]
    public async Task BorrowBook_WithValidData_ShouldSucceed()
    {
        // Arrange
        var book = TestDataHelper.CreateTestBook("Test Book", 5);
        var user = TestDataHelper.CreateTestUser("member@test.com", UserRole.Member);
        var member = TestDataHelper.CreateTestMember(user);

        var request = new BorrowBookRequest
        {
            BookId = book.Id,
            MemberId = member.Id,
            LoanPeriodDays = 14
        };

        _bookRepoMock.Setup(x => x.GetByIdAsync(book.Id)).ReturnsAsync(book);
        _memberRepoMock.Setup(x => x.GetByIdAsync(member.Id)).ReturnsAsync(member);
        _borrowRepoMock.Setup(x => x.AddAsync(It.IsAny<BorrowTransaction>()))
            .ReturnsAsync((BorrowTransaction t) => t);
        _userRepoMock.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);
        _reservationRepoMock.Setup(x => x.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Reservation, bool>>>()))
            .ReturnsAsync(new List<Reservation>());

        // Act
        var result = await _service.BorrowBookAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(book.Id, result.BookId);
        Assert.Equal(member.Id, result.MemberId);
        Assert.Equal("Borrowed", result.StatusDisplay);
        _unitOfWorkMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BorrowBook_WithUnavailableBook_ShouldFail()
    {
        // Arrange
        var book = TestDataHelper.CreateTestBook("Test Book", 0);
        var user = TestDataHelper.CreateTestUser("member@test.com", UserRole.Member);
        var member = TestDataHelper.CreateTestMember(user);

        var request = new BorrowBookRequest
        {
            BookId = book.Id,
            MemberId = member.Id,
            LoanPeriodDays = 14
        };

        _bookRepoMock.Setup(x => x.GetByIdAsync(book.Id)).ReturnsAsync(book);
        _memberRepoMock.Setup(x => x.GetByIdAsync(member.Id)).ReturnsAsync(member);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.BorrowBookAsync(request));
        _unitOfWorkMock.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReturnBook_WithValidData_ShouldSucceed()
    {
        // Arrange
        var book = TestDataHelper.CreateTestBook("Test Book", 5);
        var user = TestDataHelper.CreateTestUser("member@test.com", UserRole.Member);
        var member = TestDataHelper.CreateTestMember(user);
        var transaction = TestDataHelper.CreateTestBorrowTransaction(book, member, DateTime.UtcNow.AddDays(-5));

        var request = new ReturnBookRequest
        {
            TransactionId = transaction.Id
        };

        _borrowRepoMock.Setup(x => x.GetByIdAsync(transaction.Id)).ReturnsAsync(transaction);
        _bookRepoMock.Setup(x => x.GetByIdAsync(book.Id)).ReturnsAsync(book);
        _memberRepoMock.Setup(x => x.GetByIdAsync(member.Id)).ReturnsAsync(member);
        _userRepoMock.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);

        // Act
        var result = await _service.ReturnBookAsync(request);

        // Assert
        Assert.NotNull(result.Data);
        Assert.Equal("Returned", result.Data.StatusDisplay);
        Assert.Equal(0, result.FineAmount);
        _unitOfWorkMock.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReturnBook_WithOverdueBook_ShouldCalculateFine()
    {
        // Arrange
        var book = TestDataHelper.CreateTestBook("Test Book", 5);
        var user = TestDataHelper.CreateTestUser("member@test.com", UserRole.Member);
        var member = TestDataHelper.CreateTestMember(user);
        var transaction = TestDataHelper.CreateTestBorrowTransaction(book, member, DateTime.UtcNow.AddDays(-20));

        var request = new ReturnBookRequest
        {
            TransactionId = transaction.Id
        };

        _borrowRepoMock.Setup(x => x.GetByIdAsync(transaction.Id)).ReturnsAsync(transaction);
        _bookRepoMock.Setup(x => x.GetByIdAsync(book.Id)).ReturnsAsync(book);
        _memberRepoMock.Setup(x => x.GetByIdAsync(member.Id)).ReturnsAsync(member);
        _userRepoMock.Setup(x => x.GetByIdAsync(user.Id)).ReturnsAsync(user);

        // Act
        var result = await _service.ReturnBookAsync(request);

        // Assert
        Assert.NotNull(result.Data);
        Assert.True(result.FineAmount > 0);
        Assert.True(member.OutstandingFines > 0);
    }
}