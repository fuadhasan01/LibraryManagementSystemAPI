using FluentValidation.TestHelper;
using Library.Application.DTOs.Books;
using Library.Application.Validators.Books;
using Xunit;

namespace Library.Tests.Validators;

public class BookValidatorTests
{
    private readonly CreateBookValidator _validator = new();

    [Fact]
    public void CreateBook_WithValidData_ShouldPass()
    {
        var request = new CreateBookRequest
        {
            Title = "Test Book",
            Author = "Test Author",
            ISBN = "978-1234567890",
            PublicationYear = 2023,
            TotalCopies = 5
        };

        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void CreateBook_WithMissingTitle_ShouldFail()
    {
        var request = new CreateBookRequest
        {
            Author = "Test Author",
            ISBN = "978-1234567890",
            PublicationYear = 2023,
            TotalCopies = 5
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void CreateBook_WithInvalidISBN_ShouldFail()
    {
        var request = new CreateBookRequest
        {
            Title = "Test Book",
            Author = "Test Author",
            ISBN = "invalid",
            PublicationYear = 2023,
            TotalCopies = 5
        };

        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(x => x.ISBN);
    }
}