using AutoMapper;
using Library.Application.DTOs.Books;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BooksController : ControllerBase
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<BooksController> _logger;

    public BooksController(
        IRepository<Book> bookRepository,
        IMapper mapper,
        ILogger<BooksController> logger)
    {
        _bookRepository = bookRepository;
        _mapper = mapper;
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
            _logger.LogInformation("Getting books with filters - Page: {Page}, Search: {Search}, Genre: {Genre}",
                page, search, genre);

            var books = await _bookRepository.GetPagedAsync(page, pageSize);
            var bookDtos = _mapper.Map<IEnumerable<BookDto>>(books);

            return Ok(new
            {
                data = bookDtos,
                page,
                pageSize,
                total = await _bookRepository.CountAsync(b => true)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting books");
            return StatusCode(500, new { message = "An error occurred while retrieving books" });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBookById(Guid id)
    {
        try
        {
            var book = await _bookRepository.GetByIdAsync(id);
            if (book == null)
                return NotFound(new { message = "Book not found" });

            var bookDto = _mapper.Map<BookDto>(book);
            return Ok(bookDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting book with ID: {BookId}", id);
            return StatusCode(500, new { message = "An error occurred while retrieving the book" });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> CreateBook([FromBody] CreateBookRequest request)
    {
        try
        {
            _logger.LogInformation("Creating new book: {Title}", request.Title);

            var book = _mapper.Map<Book>(request);
            book.Id = Guid.NewGuid();
            book.CreatedAt = DateTime.UtcNow;
            book.AvailableCopies = request.TotalCopies;

            await _bookRepository.AddAsync(book);

            var bookDto = _mapper.Map<BookDto>(book);

            _logger.LogInformation("Book created successfully with ID: {BookId}", book.Id);
            return CreatedAtAction(nameof(GetBookById), new { id = book.Id }, bookDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating book");
            return StatusCode(500, new { message = "An error occurred while creating the book" });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Librarian")]
    public async Task<IActionResult> UpdateBook(Guid id, [FromBody] UpdateBookRequest request)
    {
        try
        {
            var book = await _bookRepository.GetByIdAsync(id);
            if (book == null)
                return NotFound(new { message = "Book not found" });

            // Update book properties
            _mapper.Map(request, book);
            book.UpdatedAt = DateTime.UtcNow;

            await _bookRepository.UpdateAsync(book);

            _logger.LogInformation("Book updated successfully with ID: {BookId}", id);
            return Ok(new { message = "Book updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating book with ID: {BookId}", id);
            return StatusCode(500, new { message = "An error occurred while updating the book" });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteBook(Guid id)
    {
        try
        {
            var book = await _bookRepository.GetByIdAsync(id);
            if (book == null)
                return NotFound(new { message = "Book not found" });

            await _bookRepository.DeleteAsync(book);

            _logger.LogInformation("Book deleted successfully with ID: {BookId}", id);
            return Ok(new { message = "Book deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting book with ID: {BookId}", id);
            return StatusCode(500, new { message = "An error occurred while deleting the book" });
        }
    }
}