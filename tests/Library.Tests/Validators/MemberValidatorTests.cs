using FluentValidation.TestHelper;
using Library.Application.DTOs.Members;
using Library.Application.Validators.Members;
using Xunit;

namespace Library.Tests.Validators;

public class MemberValidatorTests
{
    private readonly CreateMemberValidator _validator = new();

    [Fact]
    public void CreateMember_WithValidData_ShouldPass()
    {
        var request = new CreateMemberRequest
        {
            Email = "test@test.com",
            Password = "Test123!@#",
            FirstName = "Test",
            LastName = "User",
            Phone = "+1234567890",
            MaxBooksAllowed = 5
        };

        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CreateMember_WithInvalidEmail_ShouldFail()
    {
        var request = new CreateMemberRequest
        {
            Email = "invalid-email",
            Password = "Test123!@#",
            FirstName = "Test",
            LastName = "User",
            Phone = "+1234567890"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void CreateMember_WithWeakPassword_ShouldFail()
    {
        var request = new CreateMemberRequest
        {
            Email = "test@test.com",
            Password = "weak",
            FirstName = "Test",
            LastName = "User",
            Phone = "+1234567890"
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }
}