using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/books")]
[ApiController]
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
            .OrderBy(b => b.Title)
            .Select(b => new
            {
                id = b.Id,
                title = b.Title,
                author = b.Author,
                isbn = b.Isbn,
                category = b.Category,
                copies = b.TotalCopies,
                availableCopies = b.AvailableCopies
            })
            .ToListAsync();

        return Ok(books);
    }
}
