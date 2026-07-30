using Library.API.Services;
using Library.Application.DTOs.Members;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MembersController : ControllerBase
{
    private readonly IMemberService _memberService;
    private readonly ILogger<MembersController> _logger;

    public MembersController(
        IMemberService memberService,
        ILogger<MembersController> logger)
    {
        _memberService = memberService;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetAllMembers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null)
    {
        try
        {
            var result = await _memberService.GetAllMembersAsync(
                page,
                pageSize,
                search,
                isActive);

            return Ok(new
            {
                data = result.Data,
                page,
                pageSize,
                total = result.Total
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting members");

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving members"
            });
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetMemberById(Guid id)
    {
        try
        {
            var member = await _memberService.GetMemberByIdAsync(id);

            return Ok(member);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Member not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting member with ID: {MemberId}",
                id);

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving the member"
            });
        }
    }

    [HttpGet("user/{userId}")]
    [Authorize]
    public async Task<IActionResult> GetMemberByUserId(Guid userId)
    {
        try
        {
            var member = await _memberService.GetMemberByUserIdAsync(userId);

            return Ok(member);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Member not found for this user"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting member for user ID: {UserId}",
                userId);

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving the member"
            });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateMember(
        [FromBody] CreateMemberRequest request)
    {
        try
        {
            var member = await _memberService.CreateMemberAsync(
                request,
                User.Identity?.Name ?? "System");

            return CreatedAtAction(
                nameof(GetMemberById),
                new { id = member.Id },
                member);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating member");

            return StatusCode(500, new
            {
                message = "An error occurred while creating the member"
            });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateMember(
        Guid id,
        [FromBody] UpdateMemberRequest request)
    {
        try
        {
            await _memberService.UpdateMemberAsync(
                id,
                request,
                User.Identity?.Name ?? "System");

            return Ok(new
            {
                message = "Member updated successfully"
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error updating member with ID: {MemberId}",
                id);

            return StatusCode(500, new
            {
                message = "An error occurred while updating the member"
            });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteMember(Guid id)
    {
        try
        {
            await _memberService.DeleteMemberAsync(id);

            return Ok(new
            {
                message = "Member deleted successfully"
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Member not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error deleting member with ID: {MemberId}",
                id);

            return StatusCode(500, new
            {
                message = "An error occurred while deleting the member"
            });
        }
    }
}