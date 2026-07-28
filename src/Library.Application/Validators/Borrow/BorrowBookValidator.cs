using FluentValidation;
using Library.Application.DTOs.Borrow;

namespace Library.Application.Validators.Borrow;

public class BorrowBookValidator : AbstractValidator<BorrowBookRequest>
{
    public BorrowBookValidator()
    {
        RuleFor(x => x.BookId)
            .NotEmpty().WithMessage("Book ID is required");

        RuleFor(x => x.MemberId)
            .NotEmpty().WithMessage("Member ID is required");

        RuleFor(x => x.LoanPeriodDays)
            .InclusiveBetween(1, 30).WithMessage("Loan period must be between 1 and 30 days");

        RuleFor(x => x.Notes)
            .MaximumLength(500).WithMessage("Notes must not exceed 500 characters");
    }
}