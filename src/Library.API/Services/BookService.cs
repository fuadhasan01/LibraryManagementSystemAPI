using AutoMapper;
using Library.Application.DTOs.Books;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Library.API.Services;

public interface IBookService
{
    Task<(IEnumerable<BookDto> Data, int Total)> GetAllBooksAsync(
        int page,
        int pageSize,
        string? search,
        string? genre);

    Task<BookDto> GetBookByIdAsync(Guid id);

    Task<BookDto> CreateBookAsync(CreateBookRequest request);

    Task UpdateBookAsync(Guid id, UpdateBookRequest request);

    Task DeleteBookAsync(Guid id);
}

public class BookService : IBookService
{
    private readonly IRepository<Book> _bookRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<BookService> _logger;

    public BookService(
        IRepository<Book> bookRepository,
        IMapper mapper,
        ILogger<BookService> logger)
    {
        _bookRepository = bookRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<(IEnumerable<BookDto> Data, int Total)> GetAllBooksAsync(
        int page,
        int pageSize,
        string? search,
        string? genre)
    {
        _logger.LogInformation(
            "Getting books with filters - Page: {Page}, Search: {Search}, Genre: {Genre}",
            page,
            search,
            genre);

        var books = await _bookRepository.GetPagedAsync(
            page,
            pageSize);

        var bookDtos = _mapper.Map<IEnumerable<BookDto>>(books);

        var total = await _bookRepository.CountAsync(
            b => true);

        return (bookDtos, total);
    }

    public async Task<BookDto> GetBookByIdAsync(Guid id)
    {
        var book = await _bookRepository.GetByIdAsync(id);

        if (book == null)
            throw new KeyNotFoundException(
                $"Book with ID {id} not found");

        return _mapper.Map<BookDto>(book);
    }

    public async Task<BookDto> CreateBookAsync(
        CreateBookRequest request)
    {
        _logger.LogInformation(
            "Creating new book: {Title}",
            request.Title);

        var book = _mapper.Map<Book>(request);

        book.Id = Guid.NewGuid();
        book.CreatedAt = DateTime.UtcNow;
        book.AvailableCopies = request.TotalCopies;

        await _bookRepository.AddAsync(book);

        _logger.LogInformation(
            "Book created successfully with ID: {BookId}",
            book.Id);

        return _mapper.Map<BookDto>(book);
    }

    public async Task UpdateBookAsync(
        Guid id,
        UpdateBookRequest request)
    {
        var book = await _bookRepository.GetByIdAsync(id);

        if (book == null)
            throw new KeyNotFoundException(
                $"Book with ID {id} not found");

        _mapper.Map(request, book);

        book.UpdatedAt = DateTime.UtcNow;

        await _bookRepository.UpdateAsync(book);

        _logger.LogInformation(
            "Book updated successfully with ID: {BookId}",
            id);
    }

    public async Task DeleteBookAsync(Guid id)
    {
        var book = await _bookRepository.GetByIdAsync(id);

        if (book == null)
            throw new KeyNotFoundException(
                $"Book with ID {id} not found");

        await _bookRepository.DeleteAsync(book);

        _logger.LogInformation(
            "Book deleted successfully with ID: {BookId}",
            id);
    }
}