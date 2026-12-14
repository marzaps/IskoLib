using IskoLib.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers.Api;

// The library's books, readable by any logged-in user (Browse Books page).
// Adding and editing stays in the admin-only BooksApiController.
[ApiController]
[Route("api/catalog")]
[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class CatalogApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public CatalogApiController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /api/catalog
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var books = await _db.Books
            .AsNoTracking()
            .OrderBy(b => b.Title)
            .Select(b => new
            {
                title = b.Title,
                author = b.Author,
                isbn = b.Isbn,
                category = b.Category,
                available = b.AvailableCopies
            })
            .ToListAsync();

        return Ok(books);
    }
}