using IskoLib.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[ApiController]
[Route("api/borrowings")]
[Authorize(Roles = "Admin")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class BorrowingsApiController : ControllerBase
{
    private readonly AppDbContext _db;

    public BorrowingsApiController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /api/borrowings
    [HttpGet]
    public async Task<IActionResult> GetBorrowings()
    {
        var loans = await _db.Borrowings
            .AsNoTracking()
            .OrderByDescending(b => b.BorrowedAt)
            .Select(b => new
            {
                b.Id,
                b.User!.LibraryId,
                b.User!.FullName,
                b.BookTitle,
                b.Isbn,
                b.BorrowedAt,
                b.DueAt,
                b.ReturnedAt
            })
            .ToListAsync();

        // Dates are stored in UTC, so mark them as UTC before sending
        return Ok(loans.Select(b => new
        {
            id = b.Id,
            libraryId = b.LibraryId,
            name = b.FullName,
            book = b.BookTitle,
            isbn = b.Isbn,
            dateBorrowed = DateTime.SpecifyKind(b.BorrowedAt, DateTimeKind.Utc),
            dueDate = DateTime.SpecifyKind(b.DueAt, DateTimeKind.Utc),
            returnedDate = b.ReturnedAt == null
                ? (DateTime?)null
                : DateTime.SpecifyKind(b.ReturnedAt.Value, DateTimeKind.Utc)
        }));
    }
}
