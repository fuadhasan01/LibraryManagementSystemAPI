using FluentValidation;
using Library.Application.DTOs.Books;

namespace Library.Application.Validators.Books;

public class CreateBookValidator : AbstractValidator<CreateBookRequest>
{
    public CreateBookValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(500).WithMessage("Title must not exceed 500 characters");

        RuleFor(x => x.Author)
            .NotEmpty().WithMessage("Author is required")
            .MaximumLength(200).WithMessage("Author must not exceed 200 characters");

        RuleFor(x => x.ISBN)
            .NotEmpty().WithMessage("ISBN is required")
            .Length(10, 17).WithMessage("ISBN must be between 10 and 17 characters")
            .Matches(@"^[0-9-]+$").WithMessage("ISBN can only contain numbers and hyphens");

        RuleFor(x => x.PublicationYear)
            .InclusiveBetween(1000, DateTime.Now.Year + 1)
            .WithMessage($"Publication year must be between 1000 and {DateTime.Now.Year + 1}");

        RuleFor(x => x.TotalCopies)
            .GreaterThan(0).WithMessage("Total copies must be at least 1");

        When(x => !string.IsNullOrEmpty(x.Genre), () =>
        {
            RuleFor(x => x.Genre!)
                .MaximumLength(100).WithMessage("Genre must not exceed 100 characters");
        });
    }
}