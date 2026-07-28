using FluentValidation;
using Library.Application.DTOs.Branches;

namespace Library.Application.Validators.Branches;

public class CreateBranchValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Branch name is required")
            .MaximumLength(200).WithMessage("Branch name must not exceed 200 characters");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Branch code is required")
            .MaximumLength(20).WithMessage("Branch code must not exceed 20 characters")
            .Matches(@"^[A-Z0-9-]+$").WithMessage("Branch code can only contain uppercase letters, numbers, and hyphens");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Address is required")
            .MaximumLength(500).WithMessage("Address must not exceed 500 characters");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone number is required")
            .Matches(@"^\+?[0-9\s\-()]{10,20}$").WithMessage("Invalid phone number format");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(255).WithMessage("Email must not exceed 255 characters");

        RuleFor(x => x.OpeningTime)
            .NotEmpty().WithMessage("Opening time is required")
            .Matches(@"^([0-1]?[0-9]|2[0-3]):[0-5][0-9]$").WithMessage("Invalid time format. Use HH:MM");

        RuleFor(x => x.ClosingTime)
            .NotEmpty().WithMessage("Closing time is required")
            .Matches(@"^([0-1]?[0-9]|2[0-3]):[0-5][0-9]$").WithMessage("Invalid time format. Use HH:MM");

        When(x => !string.IsNullOrEmpty(x.Description), () =>
        {
            RuleFor(x => x.Description!)
                .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters");
        });
    }
}