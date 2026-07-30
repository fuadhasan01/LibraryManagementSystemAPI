using Library.API.Services;
using Library.Application.DTOs.Books;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BooksController : ControllerBase
{
    private readonly IBookService _bookService;
    private readonly ILogger<BooksController> _logger;

    public BooksController(
        IBookService bookService,
        ILogger<BooksController> logger)
    {
        _bookService = bookService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllBooks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? genre = null)
    {
        try
        {
            var result = await _bookService.GetAllBooksAsync(
                page,
                pageSize,
                search,
                genre);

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
            _logger.LogError(ex, "Error getting books");

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving books"
            });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBookById(Guid id)
    {
        try
        {
            var book = await _bookService.GetBookByIdAsync(id);

            return Ok(book);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Book not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting book with ID: {BookId}",
                id);

            return StatusCode(500, new
            {
                message = "An error occurred while retrieving the book"
            });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> CreateBook(
        [FromBody] CreateBookRequest request)
    {
        try
        {
            var book = await _bookService.CreateBookAsync(request);

            return CreatedAtAction(
                nameof(GetBookById),
                new { id = book.Id },
                book);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating book");

            return StatusCode(500, new
            {
                message = "An error occurred while creating the book"
            });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> UpdateBook(
        Guid id,
        [FromBody] UpdateBookRequest request)
    {
        try
        {
            await _bookService.UpdateBookAsync(
                id,
                request);

            return Ok(new
            {
                message = "Book updated successfully"
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Book not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error updating book with ID: {BookId}",
                id);

            return StatusCode(500, new
            {
                message = "An error occurred while updating the book"
            });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteBook(Guid id)
    {
        try
        {
            await _bookService.DeleteBookAsync(id);

            return Ok(new
            {
                message = "Book deleted successfully"
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                message = "Book not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error deleting book with ID: {BookId}",
                id);

            return StatusCode(500, new
            {
                message = "An error occurred while deleting the book"
            });
        }
    }
}