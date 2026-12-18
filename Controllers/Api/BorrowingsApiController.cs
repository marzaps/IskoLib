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

    // POST: /api/borrowings/5/return
    [HttpPost("{id:int}/return")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var loan = await _db.Borrowings.Include(b => b.Book).FirstOrDefaultAsync(b => b.Id == id);
        if (loan == null)
            return NotFound(new { message = "Record not found." });
        if (loan.ReturnedAt != null)
            return Conflict(new { message = "This book was already returned." });

        loan.ReturnedAt = DateTime.UtcNow;

        // Put the copy back on the shelf
        if (loan.Book != null && loan.Book.AvailableCopies < loan.Book.TotalCopies)
            loan.Book.AvailableCopies++;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
