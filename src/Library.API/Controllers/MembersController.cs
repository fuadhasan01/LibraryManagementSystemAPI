using AutoMapper;
using Library.Application.DTOs.Members;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MembersController : ControllerBase
{
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<MembersController> _logger;

    public MembersController(
        IRepository<Member> memberRepository,
        IRepository<User> userRepository,
        IMapper mapper,
        ILogger<MembersController> logger)
    {
        _memberRepository = memberRepository;
        _userRepository = userRepository;
        _mapper = mapper;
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
            _logger.LogInformation("Getting members with filters - Page: {Page}, Search: {Search}", page, search);

            var members = await _memberRepository.GetPagedAsync(page, pageSize);
            var memberDtos = new List<MemberDto>();

            foreach (var member in members)
            {
                var user = await _userRepository.GetByIdAsync(member.UserId);
                var dto = _mapper.Map<MemberDto>(member);
                dto.Email = user?.Email ?? string.Empty;
                dto.FirstName = user?.FirstName ?? string.Empty;
                dto.LastName = user?.LastName ?? string.Empty;
                memberDtos.Add(dto);
            }

            var total = await _memberRepository.CountAsync(m =>
                !m.IsDeleted && (isActive == null || m.IsActive == isActive));

            return Ok(new
            {
                data = memberDtos,
                page,
                pageSize,
                total
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting members");
            return StatusCode(500, new { message = "An error occurred while retrieving members" });
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> GetMemberById(Guid id)
    {
        try
        {
            var member = await _memberRepository.GetByIdAsync(id);
            if (member == null)
                return NotFound(new { message = "Member not found" });

            var user = await _userRepository.GetByIdAsync(member.UserId);
            var dto = _mapper.Map<MemberDto>(member);
            dto.Email = user?.Email ?? string.Empty;
            dto.FirstName = user?.FirstName ?? string.Empty;
            dto.LastName = user?.LastName ?? string.Empty;

            return Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting member with ID: {MemberId}", id);
            return StatusCode(500, new { message = "An error occurred while retrieving the member" });
        }
    }

    [HttpGet("user/{userId}")]
    [Authorize]
    public async Task<IActionResult> GetMemberByUserId(Guid userId)
    {
        try
        {
            var members = await _memberRepository.FindAsync(m => m.UserId == userId);
            var member = members.FirstOrDefault();

            if (member == null)
                return NotFound(new { message = "Member not found for this user" });

            var user = await _userRepository.GetByIdAsync(member.UserId);
            var dto = _mapper.Map<MemberDto>(member);
            dto.Email = user?.Email ?? string.Empty;
            dto.FirstName = user?.FirstName ?? string.Empty;
            dto.LastName = user?.LastName ?? string.Empty;

            return Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting member for user ID: {UserId}", userId);
            return StatusCode(500, new { message = "An error occurred while retrieving the member" });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateMember([FromBody] CreateMemberRequest request)
    {
        try
        {
            _logger.LogInformation("Creating new member with email: {Email}", request.Email);

            // Check if user already exists
            var existingUsers = await _userRepository.FindAsync(u => u.Email == request.Email);
            if (existingUsers.Any())
                return Conflict(new { message = "User with this email already exists" });

            // Create user
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = request.Email,
                PasswordHash = request.Password, // In production, hash this
                FirstName = request.FirstName,
                LastName = request.LastName,
                Role = UserRole.Member,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.Identity?.Name ?? "System"
            };

            await _userRepository.AddAsync(user);

            // Generate membership number
            var membershipNumber = GenerateMembershipNumber();

            // Create member
            var member = new Member
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                MembershipNumber = membershipNumber,
                Phone = request.Phone,
                Address = request.Address,
                MembershipDate = DateTime.UtcNow,
                MembershipExpiryDate = DateTime.UtcNow.AddYears(1),
                IsActive = true,
                OutstandingFines = 0,
                MaxBooksAllowed = request.MaxBooksAllowed,
                CurrentBorrowedCount = 0,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User.Identity?.Name ?? "System"
            };

            await _memberRepository.AddAsync(member);

            var dto = _mapper.Map<MemberDto>(member);
            dto.Email = user.Email;
            dto.FirstName = user.FirstName;
            dto.LastName = user.LastName;

            _logger.LogInformation("Member created successfully with ID: {MemberId}", member.Id);
            return CreatedAtAction(nameof(GetMemberById), new { id = member.Id }, dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating member");
            return StatusCode(500, new { message = "An error occurred while creating the member" });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateMember(Guid id, [FromBody] UpdateMemberRequest request)
    {
        try
        {
            var member = await _memberRepository.GetByIdAsync(id);
            if (member == null)
                return NotFound(new { message = "Member not found" });

            var user = await _userRepository.GetByIdAsync(member.UserId);
            if (user == null)
                return NotFound(new { message = "User not found" });

            // Update user
            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = User.Identity?.Name ?? "System";

            // Update member
            member.Phone = request.Phone;
            member.Address = request.Address;
            member.IsActive = request.IsActive;
            member.MaxBooksAllowed = request.MaxBooksAllowed;
            member.UpdatedAt = DateTime.UtcNow;
            member.UpdatedBy = User.Identity?.Name ?? "System";

            await _userRepository.UpdateAsync(user);
            await _memberRepository.UpdateAsync(member);

            _logger.LogInformation("Member updated successfully with ID: {MemberId}", id);
            return Ok(new { message = "Member updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating member with ID: {MemberId}", id);
            return StatusCode(500, new { message = "An error occurred while updating the member" });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteMember(Guid id)
    {
        try
        {
            var member = await _memberRepository.GetByIdAsync(id);
            if (member == null)
                return NotFound(new { message = "Member not found" });

            // Check if member has outstanding borrows
            // This would be implemented with borrow transaction check

            member.IsDeleted = true;
            member.IsActive = false;
            await _memberRepository.UpdateAsync(member);

            _logger.LogInformation("Member deleted successfully with ID: {MemberId}", id);
            return Ok(new { message = "Member deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting member with ID: {MemberId}", id);
            return StatusCode(500, new { message = "An error occurred while deleting the member" });
        }
    }

    private string GenerateMembershipNumber()
    {
        var prefix = "LIB";
        var year = DateTime.UtcNow.Year.ToString().Substring(2);
        var random = new Random().Next(10000, 99999).ToString();
        return $"{prefix}-{year}-{random}";
    }
}