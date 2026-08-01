using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Library.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Library.Tests.Integration;

public class SimpleIntegrationTest : IAsyncLifetime
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _dbContext;

    public SimpleIntegrationTest()
    {
        var services = new ServiceCollection();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase("TestDb"));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        _serviceProvider = services.BuildServiceProvider();
        _dbContext = _serviceProvider.GetRequiredService<ApplicationDbContext>();
    }

    public async Task InitializeAsync()
    {
        await _dbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbContext.Database.EnsureDeletedAsync();
        await _dbContext.DisposeAsync();
    }

    [Fact]
    public async Task Database_CanAddAndRetrieveBook()
    {
        // Arrange
        var book = new Book
        {
            Id = Guid.NewGuid(),
            Title = "Integration Test Book",
            Author = "Test Author",
            ISBN = "978-1234567890",
            TotalCopies = 5,
            AvailableCopies = 5,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };

        // Act
        await _dbContext.Books.AddAsync(book);
        await _dbContext.SaveChangesAsync();

        var retrievedBook = await _dbContext.Books.FindAsync(book.Id);

        // Assert
        Assert.NotNull(retrievedBook);
        Assert.Equal(book.Title, retrievedBook.Title);
        Assert.Equal(book.Author, retrievedBook.Author);
    }

    [Fact]
    public async Task Database_CanAddAndRetrieveBranch()
    {
        // Arrange
        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            Name = "Integration Test Branch",
            Code = "ITEST",
            Address = "123 Test St",
            Phone = "+1-555-1234",
            Email = "test@branch.com",
            IsActive = true,
            OpeningTime = TimeSpan.FromHours(9),
            ClosingTime = TimeSpan.FromHours(17),
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "System"
        };

        // Act
        await _dbContext.Branches.AddAsync(branch);
        await _dbContext.SaveChangesAsync();

        var retrievedBranch = await _dbContext.Branches.FindAsync(branch.Id);

        // Assert
        Assert.NotNull(retrievedBranch);
        Assert.Equal(branch.Name, retrievedBranch.Name);
        Assert.Equal(branch.Code, retrievedBranch.Code);
    }
}