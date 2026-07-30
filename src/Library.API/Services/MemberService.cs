using AutoMapper;
using Library.Application.DTOs.Members;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Library.API.Services;

public interface IMemberService
{
    Task<(IEnumerable<MemberDto> Data, int Total)> GetAllMembersAsync(
        int page,
        int pageSize,
        string? search,
        bool? isActive);

    Task<MemberDto> GetMemberByIdAsync(Guid id);

    Task<MemberDto> GetMemberByUserIdAsync(Guid userId);

    Task<MemberDto> CreateMemberAsync(
        CreateMemberRequest request,
        string createdBy);

    Task UpdateMemberAsync(
        Guid id,
        UpdateMemberRequest request,
        string updatedBy);

    Task DeleteMemberAsync(Guid id);
}

public class MemberService : IMemberService
{
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<User> _userRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<MemberService> _logger;

    public MemberService(
        IRepository<Member> memberRepository,
        IRepository<User> userRepository,
        IMapper mapper,
        ILogger<MemberService> logger)
    {
        _memberRepository = memberRepository;
        _userRepository = userRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<(IEnumerable<MemberDto> Data, int Total)> GetAllMembersAsync(
        int page,
        int pageSize,
        string? search,
        bool? isActive)
    {
        _logger.LogInformation(
            "Getting members with filters - Page: {Page}, Search: {Search}",
            page,
            search);

        var members = await _memberRepository.GetPagedAsync(page, pageSize);

        var memberDtos = new List<MemberDto>();

        foreach (var member in members)
        {
            var user = await _userRepository.GetByIdAsync(member.UserId);
            var dto = MapToDto(member, user);
            memberDtos.Add(dto);
        }

        var total = await _memberRepository.CountAsync(
            m => !m.IsDeleted &&
                 (isActive == null || m.IsActive == isActive));

        return (memberDtos, total);
    }

    public async Task<MemberDto> GetMemberByIdAsync(Guid id)
    {
        var member = await _memberRepository.GetByIdAsync(id);
        if (member == null)
            throw new KeyNotFoundException(
                $"Member with ID {id} not found");

        var user = await _userRepository.GetByIdAsync(member.UserId);
        return MapToDto(member, user);
    }

    public async Task<MemberDto> GetMemberByUserIdAsync(Guid userId)
    {
        var members = await _memberRepository.FindAsync(
            m => m.UserId == userId);
        var member = members.FirstOrDefault();
        if (member == null)
            throw new KeyNotFoundException(
                $"Member not found for user {userId}");
        var user = await _userRepository.GetByIdAsync(member.UserId);

        return MapToDto(member, user);
    }

    public async Task<MemberDto> CreateMemberAsync(
        CreateMemberRequest request,
        string createdBy)
    {
        _logger.LogInformation(
            "Creating new member with email: {Email}",
            request.Email);
        // Check if user already exists
        var existingUsers = await _userRepository.FindAsync(
            u => u.Email == request.Email);
        if (existingUsers.Any())
        {
            throw new InvalidOperationException(
                "User with this email already exists");
        }

        // Create user
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            PasswordHash = request.Password, // Hash password in production
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = UserRole.Member,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy
        };
        await _userRepository.AddAsync(user);

        // Create member
        var member = new Member
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            MembershipNumber = GenerateMembershipNumber(),
            Phone = request.Phone,
            Address = request.Address,
            MembershipDate = DateTime.UtcNow,
            MembershipExpiryDate = DateTime.UtcNow.AddYears(1),
            IsActive = true,
            OutstandingFines = 0,
            MaxBooksAllowed = request.MaxBooksAllowed,
            CurrentBorrowedCount = 0,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = createdBy
        };
        await _memberRepository.AddAsync(member);

        _logger.LogInformation(
            "Member created successfully with ID: {MemberId}",
            member.Id);

        return MapToDto(member, user);
    }

    public async Task UpdateMemberAsync(
        Guid id,
        UpdateMemberRequest request,
        string updatedBy)
    {
        var member = await _memberRepository.GetByIdAsync(id);
        if (member == null)
            throw new KeyNotFoundException(
                $"Member with ID {id} not found");
        var user = await _userRepository.GetByIdAsync(member.UserId);
        if (user == null)
            throw new KeyNotFoundException(
                $"User with ID {member.UserId} not found");

        // Update user
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = updatedBy;

        // Update member
        member.Phone = request.Phone;
        member.Address = request.Address;
        member.IsActive = request.IsActive;
        member.MaxBooksAllowed = request.MaxBooksAllowed;
        member.UpdatedAt = DateTime.UtcNow;
        member.UpdatedBy = updatedBy;

        await _userRepository.UpdateAsync(user);
        await _memberRepository.UpdateAsync(member);

        _logger.LogInformation(
            "Member updated successfully with ID: {MemberId}",
            id);
    }

    public async Task DeleteMemberAsync(Guid id)
    {
        var member = await _memberRepository.GetByIdAsync(id);
        if (member == null)
            throw new KeyNotFoundException(
                $"Member with ID {id} not found");

        // Check if member has outstanding borrows
        // This can be implemented when BorrowTransaction is available.

        member.IsDeleted = true;
        member.IsActive = false;
        member.UpdatedAt = DateTime.UtcNow;
        await _memberRepository.UpdateAsync(member);

        _logger.LogInformation(
            "Member deleted successfully with ID: {MemberId}",
            id);
    }

    private MemberDto MapToDto(Member member, User? user)
    {
        var dto = _mapper.Map<MemberDto>(member);
        dto.Email = user?.Email ?? string.Empty;
        dto.FirstName = user?.FirstName ?? string.Empty;
        dto.LastName = user?.LastName ?? string.Empty;
        return dto;
    }

    private string GenerateMembershipNumber()
    {
        var prefix = "LIB";
        var year = DateTime.UtcNow.Year.ToString().Substring(2);
        var random = new Random().Next(10000, 99999);

        return $"{prefix}-{year}-{random}";
    }
}