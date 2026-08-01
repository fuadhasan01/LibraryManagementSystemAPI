using AutoMapper;
using Library.API.Services;
using Library.Application.DTOs.Branches;
using Library.Application.Interfaces;
using Library.Application.Mappings;
using Library.Domain.Entities;
using Library.Tests.Helpers;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Library.Tests.Services;

public class BranchServiceTests
{
    private readonly Mock<IRepository<Branch>> _branchRepoMock;
    private readonly Mock<IRepository<BranchInventory>> _inventoryRepoMock;
    private readonly Mock<IRepository<Book>> _bookRepoMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly IMapper _mapper;
    private readonly BranchService _service;

    public BranchServiceTests()
    {
        _branchRepoMock = new Mock<IRepository<Branch>>();
        _inventoryRepoMock = new Mock<IRepository<BranchInventory>>();
        _bookRepoMock = new Mock<IRepository<Book>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        var loggerMock = new Mock<ILogger<BranchService>>();

        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();

        _service = new BranchService(
            _branchRepoMock.Object,
            _inventoryRepoMock.Object,
            _bookRepoMock.Object,
            _unitOfWorkMock.Object,
            loggerMock.Object);
    }

    [Fact]
    public async Task CreateBranch_WithValidData_ShouldSucceed()
    {
        // Arrange
        var request = new CreateBranchRequest
        {
            Name = "Test Branch",
            Code = "TEST",
            Address = "123 Test St",
            Phone = "+1-555-1234",
            Email = "test@branch.com",
            OpeningTime = "09:00",
            ClosingTime = "17:00"
        };

        _branchRepoMock.Setup(x => x.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Branch, bool>>>()))
            .ReturnsAsync(new List<Branch>());
        _branchRepoMock.Setup(x => x.AddAsync(It.IsAny<Branch>()))
            .ReturnsAsync((Branch b) => b);

        // Act
        var result = await _service.CreateBranchAsync(request, "TestUser");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(request.Name, result.Name);
        Assert.Equal(request.Code, result.Code);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task CreateBranch_WithDuplicateCode_ShouldFail()
    {
        // Arrange
        var request = new CreateBranchRequest
        {
            Name = "Test Branch",
            Code = "TEST",
            Address = "123 Test St",
            Phone = "+1-555-1234",
            Email = "test@branch.com",
            OpeningTime = "09:00",
            ClosingTime = "17:00"
        };

        var existingBranch = new Branch { Code = "TEST" };
        _branchRepoMock.Setup(x => x.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Branch, bool>>>()))
            .ReturnsAsync(new List<Branch> { existingBranch });

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateBranchAsync(request, "TestUser"));
    }

    [Fact]
    public async Task GetBranchById_ShouldReturnBranch()
    {
        // Arrange
        var branchId = Guid.NewGuid();
        var branch = new Branch
        {
            Id = branchId,
            Name = "Test Branch",
            Code = "TEST",
            Address = "123 Test St",
            Phone = "+1-555-1234",
            Email = "test@branch.com",
            IsActive = true,
            OpeningTime = TimeSpan.FromHours(9),
            ClosingTime = TimeSpan.FromHours(17)
        };

        _branchRepoMock.Setup(x => x.GetByIdAsync(branchId))
            .ReturnsAsync(branch);

        // Act
        var result = await _service.GetBranchByIdAsync(branchId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(branchId, result.Id);
        Assert.Equal(branch.Name, result.Name);
    }
}