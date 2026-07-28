using Library.Application.DTOs.Branches;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Library.API.Services;

public interface IBranchService
{
    Task<BranchDto> GetBranchByIdAsync(Guid id);
    Task<IEnumerable<BranchDto>> GetAllBranchesAsync();
    Task<BranchDto> CreateBranchAsync(CreateBranchRequest request, string createdBy);
    Task UpdateBranchAsync(Guid id, UpdateBranchRequest request, string updatedBy);
    Task DeleteBranchAsync(Guid id);
    Task<BranchInventoryDto> UpdateInventoryAsync(UpdateBranchInventoryRequest request);
    Task<BranchInventoryDto> GetInventoryByBranchAndBookAsync(Guid branchId, Guid bookId);
    Task<IEnumerable<BranchInventoryDto>> GetInventoryByBranchAsync(Guid branchId);
}

public class BranchService : IBranchService
{
    private readonly IRepository<Branch> _branchRepository;
    private readonly IRepository<BranchInventory> _inventoryRepository;
    private readonly IRepository<Book> _bookRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<BranchService> _logger;

    public BranchService(
        IRepository<Branch> branchRepository,
        IRepository<BranchInventory> inventoryRepository,
        IRepository<Book> bookRepository,
        IUnitOfWork unitOfWork,
        ILogger<BranchService> logger)
    {
        _branchRepository = branchRepository;
        _inventoryRepository = inventoryRepository;
        _bookRepository = bookRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<BranchDto> GetBranchByIdAsync(Guid id)
    {
        var branch = await _branchRepository.GetByIdAsync(id);
        if (branch == null)
            throw new KeyNotFoundException($"Branch with ID {id} not found");

        return MapToDto(branch);
    }

    public async Task<IEnumerable<BranchDto>> GetAllBranchesAsync()
    {
        var branches = await _branchRepository.GetAllAsync();
        var branchDtos = new List<BranchDto>();

        foreach (var branch in branches)
        {
            branchDtos.Add(MapToDto(branch));
        }

        return branchDtos;
    }

    public async Task<BranchDto> CreateBranchAsync(CreateBranchRequest request, string createdBy)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync();

            // Check if code already exists
            var existingBranches = await _branchRepository.FindAsync(b => b.Code == request.Code);
            if (existingBranches.Any())
                throw new InvalidOperationException($"Branch with code {request.Code} already exists");

            // Check if email already exists
            var emailExists = await _branchRepository.FindAsync(b => b.Email == request.Email);
            if (emailExists.Any())
                throw new InvalidOperationException($"Branch with email {request.Email} already exists");

            var branch = new Branch
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Code = request.Code.ToUpper(),
                Address = request.Address,
                Phone = request.Phone,
                Email = request.Email,
                IsActive = true,
                OpeningTime = TimeSpan.Parse(request.OpeningTime),
                ClosingTime = TimeSpan.Parse(request.ClosingTime),
                Description = request.Description,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdBy
            };

            await _branchRepository.AddAsync(branch);
            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation("Branch created successfully - ID: {BranchId}, Code: {Code}",
                branch.Id, branch.Code);

            return MapToDto(branch);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error creating branch");
            throw;
        }
    }

    public async Task UpdateBranchAsync(Guid id, UpdateBranchRequest request, string updatedBy)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync();

            var branch = await _branchRepository.GetByIdAsync(id);
            if (branch == null)
                throw new KeyNotFoundException($"Branch with ID {id} not found");

            // Update fields
            branch.Name = request.Name;
            branch.Address = request.Address;
            branch.Phone = request.Phone;
            branch.Email = request.Email;
            branch.IsActive = request.IsActive;
            branch.OpeningTime = TimeSpan.Parse(request.OpeningTime);
            branch.ClosingTime = TimeSpan.Parse(request.ClosingTime);
            branch.Description = request.Description;
            branch.Latitude = request.Latitude;
            branch.Longitude = request.Longitude;
            branch.UpdatedAt = DateTime.UtcNow;
            branch.UpdatedBy = updatedBy;

            await _branchRepository.UpdateAsync(branch);
            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation("Branch updated successfully - ID: {BranchId}", id);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error updating branch with ID: {BranchId}", id);
            throw;
        }
    }

    public async Task DeleteBranchAsync(Guid id)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync();

            var branch = await _branchRepository.GetByIdAsync(id);
            if (branch == null)
                throw new KeyNotFoundException($"Branch with ID {id} not found");

            // Check if branch has active inventory
            var inventory = await _inventoryRepository.FindAsync(i => i.BranchId == id && i.TotalCopies > 0);
            if (inventory.Any())
                throw new InvalidOperationException("Cannot delete branch with active inventory");

            // Soft delete
            branch.IsDeleted = true;
            branch.IsActive = false;
            branch.UpdatedAt = DateTime.UtcNow;

            await _branchRepository.UpdateAsync(branch);
            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation("Branch deleted successfully - ID: {BranchId}", id);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error deleting branch with ID: {BranchId}", id);
            throw;
        }
    }

    public async Task<BranchInventoryDto> UpdateInventoryAsync(UpdateBranchInventoryRequest request)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync();

            // Validate branch exists
            var branch = await _branchRepository.GetByIdAsync(request.BranchId);
            if (branch == null)
                throw new KeyNotFoundException($"Branch with ID {request.BranchId} not found");

            // Validate book exists
            var book = await _bookRepository.GetByIdAsync(request.BookId);
            if (book == null)
                throw new KeyNotFoundException($"Book with ID {request.BookId} not found");

            // Check if inventory record exists
            var existingInventory = await _inventoryRepository.FindAsync(
                i => i.BranchId == request.BranchId && i.BookId == request.BookId);

            BranchInventory inventory;

            if (existingInventory.Any())
            {
                inventory = existingInventory.First();
                inventory.TotalCopies = request.TotalCopies;
                inventory.AvailableCopies = request.TotalCopies - inventory.ReservedCopies;
                inventory.LocationInBranch = request.LocationInBranch ?? inventory.LocationInBranch;
                inventory.LastInventoryCheck = DateTime.UtcNow;
                inventory.UpdatedAt = DateTime.UtcNow;

                await _inventoryRepository.UpdateAsync(inventory);
            }
            else
            {
                inventory = new BranchInventory
                {
                    Id = Guid.NewGuid(),
                    BranchId = request.BranchId,
                    BookId = request.BookId,
                    TotalCopies = request.TotalCopies,
                    AvailableCopies = request.TotalCopies,
                    ReservedCopies = 0,
                    LocationInBranch = request.LocationInBranch,
                    LastInventoryCheck = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };

                await _inventoryRepository.AddAsync(inventory);
            }

            // Update book's deprecated fields for backward compatibility
            // In a production system, these would be removed
            var allInventory = await _inventoryRepository.FindAsync(i => i.BookId == request.BookId);
            book.TotalCopies = allInventory.Sum(i => i.TotalCopies);
            book.AvailableCopies = allInventory.Sum(i => i.AvailableCopies);
            await _bookRepository.UpdateAsync(book);

            await _unitOfWork.CommitTransactionAsync();

            _logger.LogInformation("Inventory updated - Branch: {BranchId}, Book: {BookId}, Copies: {Copies}",
                request.BranchId, request.BookId, request.TotalCopies);

            return MapToInventoryDto(inventory);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync();
            _logger.LogError(ex, "Error updating inventory");
            throw;
        }
    }

    public async Task<BranchInventoryDto> GetInventoryByBranchAndBookAsync(Guid branchId, Guid bookId)
    {
        var inventory = await _inventoryRepository.FindAsync(
            i => i.BranchId == branchId && i.BookId == bookId);

        var item = inventory.FirstOrDefault();
        if (item == null)
            throw new KeyNotFoundException($"Inventory not found for branch {branchId} and book {bookId}");

        return MapToInventoryDto(item);
    }

    public async Task<IEnumerable<BranchInventoryDto>> GetInventoryByBranchAsync(Guid branchId)
    {
        var inventory = await _inventoryRepository.FindAsync(i => i.BranchId == branchId);
        var inventoryDtos = new List<BranchInventoryDto>();

        foreach (var item in inventory)
        {
            inventoryDtos.Add(MapToInventoryDto(item));
        }

        return inventoryDtos;
    }

    private BranchDto MapToDto(Branch branch)
    {
        return new BranchDto
        {
            Id = branch.Id,
            Name = branch.Name,
            Code = branch.Code,
            Address = branch.Address,
            Phone = branch.Phone,
            Email = branch.Email,
            IsActive = branch.IsActive,
            OpeningTime = branch.OpeningTime.ToString(@"hh\:mm"),
            ClosingTime = branch.ClosingTime.ToString(@"hh\:mm"),
            Description = branch.Description,
            Latitude = branch.Latitude,
            Longitude = branch.Longitude,
            CreatedAt = branch.CreatedAt
        };
    }

    private BranchInventoryDto MapToInventoryDto(BranchInventory inventory)
    {
        return new BranchInventoryDto
        {
            BranchId = inventory.BranchId,
            BranchName = inventory.Branch?.Name ?? "Unknown",
            BookId = inventory.BookId,
            BookTitle = inventory.Book?.Title ?? "Unknown",
            BookAuthor = inventory.Book?.Author ?? "Unknown",
            BookISBN = inventory.Book?.ISBN ?? "Unknown",
            TotalCopies = inventory.TotalCopies,
            AvailableCopies = inventory.AvailableCopies,
            ReservedCopies = inventory.ReservedCopies,
            LocationInBranch = inventory.LocationInBranch,
            LastInventoryCheck = inventory.LastInventoryCheck
        };
    }
}