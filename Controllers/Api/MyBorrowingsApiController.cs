using IskoLib.Data;
using IskoLib.Models;
using IskoLib.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers.Api;

[ApiController]
[Route("api/my-borrowings")]
[Authorize]
[AutoValidateAntiforgeryToken]
public class MyBorrowingsApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public MyBorrowingsApiController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpPost]
    public async Task<IActionResult> Borrow(ManualBorrowViewModel input)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        if (string.IsNullOrEmpty(user.StudentNumber))
            return BadRequest(new { message = "Please complete the Registration form first." });

        var title = input.BookTitle.Trim();
        var isbn = (input.BookIsbn ?? "").Replace("-", "").Replace(" ", "").ToUpperInvariant();

        var book = isbn == ""
            ? null
            : await _db.Books.FirstOrDefaultAsync(b => b.Isbn.Replace("-", "").Replace(" ", "") == isbn);

        if (book != null)
        {
            if (book.AvailableCopies <= 0)
                return Conflict(new { message = "No copies of this book are available." });

            title = book.Title;
            isbn = book.Isbn;
        }

        if (await _db.Borrowings.AnyAsync(b => b.UserId == user.Id && b.Isbn == isbn && b.ReturnedAt == null))
            return Conflict(new { message = isbn == ""
                ? "You already have a book without an ISBN. Please enter this book's ISBN."
                : "You already borrowed this book and have not returned it." });

        var settings = await _db.LibrarySettings.FirstOrDefaultAsync() ?? new LibrarySettings();
        var current = await _db.Borrowings.CountAsync(b => b.UserId == user.Id && b.ReturnedAt == null);
        if (current >= settings.BorrowLimit)
            return Conflict(new { message = $"You reached the borrow limit ({settings.BorrowLimit} books)." });

        _db.Borrowings.Add(new Borrowing
        {
            UserId = user.Id,
            BookId = book?.Id,
            BookTitle = title,
            Isbn = isbn,
            BorrowedAt = DateTime.UtcNow,
            DueAt = DateTime.UtcNow.AddDays(settings.LoanPeriodDays)
        });

        if (book != null) book.AvailableCopies--;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
