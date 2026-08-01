using FluentValidation.TestHelper;
using Library.Application.DTOs.Books;
using Library.Application.Validators.Books;

namespace Library.Tests.Validators;

public class CreateBookValidatorTests
{
    private readonly CreateBookValidator _validator;

    public CreateBookValidatorTests()
    {
        _validator = new CreateBookValidator();
    }

    [Fact]
    public void Validate_WithValidRequest_ShouldNotHaveErrors()
    {
        // Arrange
        var request = new CreateBookRequest
        {
            Title = "Test Book",
            Author = "Test Author",
            ISBN = "978-1234567890",
            PublicationYear = 2023,
            TotalCopies = 5
        };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_MissingTitle_ShouldHaveError()
    {
        // Arrange
        var request = new CreateBookRequest
        {
            Author = "Test Author",
            ISBN = "978-1234567890",
            PublicationYear = 2023,
            TotalCopies = 5
        };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Title)
              .WithErrorMessage("Title is required");
    }

    [Fact]
    public void Validate_InvalidISBN_ShouldHaveError()
    {
        // Arrange
        var request = new CreateBookRequest
        {
            Title = "Test Book",
            Author = "Test Author",
            ISBN = "invalid-isbn",
            PublicationYear = 2023,
            TotalCopies = 5
        };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ISBN)
              .WithErrorMessage("ISBN can only contain numbers and hyphens");
    }

    [Fact]
    public void Validate_NegativeCopies_ShouldHaveError()
    {
        // Arrange
        var request = new CreateBookRequest
        {
            Title = "Test Book",
            Author = "Test Author",
            ISBN = "978-1234567890",
            PublicationYear = 2023,
            TotalCopies = 0
        };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TotalCopies)
              .WithErrorMessage("Total copies must be at least 1");
    }

    [Theory]
    [InlineData(999)]
    [InlineData(3000)]
    public void Validate_InvalidPublicationYear_ShouldHaveError(int year)
    {
        // Arrange
        var request = new CreateBookRequest
        {
            Title = "Test Book",
            Author = "Test Author",
            ISBN = "978-1234567890",
            PublicationYear = year,
            TotalCopies = 5
        };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.PublicationYear);
    }
}