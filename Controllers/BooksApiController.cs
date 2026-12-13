using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[ApiController]
[Route("api/books")]
[Authorize(Roles = "Admin")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[AutoValidateAntiforgeryToken] // checks the token POST, PUT and DELETE

public class BooksApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public BooksApiController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /api/books
    [HttpGet]
    public async Task<IActionResult> GetBooks()
    {
        var books = await _db.Books
            .AsNoTracking()
            .OrderBy(b => b.Title)
            .Select(b => new
            {
                id = b.Id,
                title = b.Title,
                author = b.Author,
                isbn = b.Isbn,
                category = b.Category,
                copies = b.TotalCopies
            })
            .ToListAsync();

        return Ok(books);
    }

    // POST: /api/books
    [HttpPost]
    public async Task<IActionResult> Create(Book input)
    {
        if (input.TotalCopies < 1)
            return BadRequest(new { message = "Copies must be at least 1." });

        var isbn = input.Isbn.Trim();
        if (await _db.Books.AnyAsync(b => b.Isbn == isbn))
            return Conflict(new { message = "A book with this ISBN already exists." });

        // Copy only the allowed fields, so the request cannot set the Id or AvailableCopies
        _db.Books.Add(new Book
        {
            Title = input.Title.Trim(),
            Author = input.Author.Trim(),
            Isbn = isbn,
            Category = input.Category.Trim(),
            TotalCopies = input.TotalCopies,
            AvailableCopies = input.TotalCopies
        });
        await _db.SaveChangesAsync();

        return NoContent();
    }

    // PUT: /api/books/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Book input)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null)
            return NotFound(new { message = "Book not found." });

        var isbn = input.Isbn.Trim();
        if (await _db.Books.AnyAsync(b => b.Isbn == isbn && b.Id != id))
            return Conflict(new { message = "A book with this ISBN already exists." });

        var borrowed = await _db.Borrowings.CountAsync(b => b.BookId == id && b.ReturnedAt == null);
        if (input.TotalCopies < Math.Max(borrowed, 1))
            return BadRequest(new { message = $"Copies must be at least {Math.Max(borrowed, 1)}." });

        book.Title = input.Title.Trim();
        book.Author = input.Author.Trim();
        book.Isbn = isbn;
        book.Category = input.Category.Trim();
        book.TotalCopies = input.TotalCopies;
        book.AvailableCopies = input.TotalCopies - borrowed;
        await _db.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: /api/books/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null)
            return NotFound(new { message = "Book not found." });

        // Borrowing history must be kept (see AppDbContext)
        if (await _db.Borrowings.AnyAsync(b => b.BookId == id))
            return Conflict(new { message = "This book has borrowing records, so it cannot be deleted." });

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
