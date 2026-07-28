using Library.API.Services;
using Library.Application.DTOs.Branches;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BranchesController : ControllerBase
{
    private readonly IBranchService _branchService;
    private readonly ILogger<BranchesController> _logger;

    public BranchesController(
        IBranchService branchService,
        ILogger<BranchesController> logger)
    {
        _branchService = branchService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetAllBranches()
    {
        try
        {
            _logger.LogInformation("Getting all branches");
            var branches = await _branchService.GetAllBranchesAsync();
            return Ok(new
            {
                data = branches,
                total = branches.Count()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting branches");
            return StatusCode(500, new { message = "An error occurred while retrieving branches" });
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetBranchById(Guid id)
    {
        try
        {
            var branch = await _branchService.GetBranchByIdAsync(id);
            return Ok(branch);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Branch not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting branch with ID: {BranchId}", id);
            return StatusCode(500, new { message = "An error occurred while retrieving the branch" });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateBranch([FromBody] CreateBranchRequest request)
    {
        try
        {
            _logger.LogInformation("Creating new branch: {Name}", request.Name);

            var branch = await _branchService.CreateBranchAsync(
                request,
                User.Identity?.Name ?? "System");

            return CreatedAtAction(nameof(GetBranchById), new { id = branch.Id }, branch);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating branch");
            return StatusCode(500, new { message = "An error occurred while creating the branch" });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateBranch(Guid id, [FromBody] UpdateBranchRequest request)
    {
        try
        {
            _logger.LogInformation("Updating branch with ID: {BranchId}", id);

            await _branchService.UpdateBranchAsync(
                id,
                request,
                User.Identity?.Name ?? "System");

            return Ok(new { message = "Branch updated successfully" });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Branch not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating branch with ID: {BranchId}", id);
            return StatusCode(500, new { message = "An error occurred while updating the branch" });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteBranch(Guid id)
    {
        try
        {
            _logger.LogInformation("Deleting branch with ID: {BranchId}", id);

            await _branchService.DeleteBranchAsync(id);

            return Ok(new { message = "Branch deleted successfully" });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Branch not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting branch with ID: {BranchId}", id);
            return StatusCode(500, new { message = "An error occurred while deleting the branch" });
        }
    }

    [HttpGet("{id}/inventory")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetBranchInventory(Guid id)
    {
        try
        {
            _logger.LogInformation("Getting inventory for branch: {BranchId}", id);

            var inventory = await _branchService.GetInventoryByBranchAsync(id);

            return Ok(new
            {
                branchId = id,
                data = inventory,
                total = inventory.Count()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting branch inventory for ID: {BranchId}", id);
            return StatusCode(500, new { message = "An error occurred while retrieving branch inventory" });
        }
    }

    [HttpGet("{branchId}/inventory/{bookId}")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetBranchBookInventory(Guid branchId, Guid bookId)
    {
        try
        {
            var inventory = await _branchService.GetInventoryByBranchAndBookAsync(branchId, bookId);
            return Ok(inventory);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Inventory not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting branch inventory for Branch: {BranchId}, Book: {BookId}",
                branchId, bookId);
            return StatusCode(500, new { message = "An error occurred while retrieving inventory" });
        }
    }

    [HttpPost("inventory")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateInventory([FromBody] UpdateBranchInventoryRequest request)
    {
        try
        {
            _logger.LogInformation("Updating inventory - Branch: {BranchId}, Book: {BookId}",
                request.BranchId, request.BookId);

            var inventory = await _branchService.UpdateInventoryAsync(request);

            return Ok(inventory);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating inventory");
            return StatusCode(500, new { message = "An error occurred while updating inventory" });
        }
    }
}