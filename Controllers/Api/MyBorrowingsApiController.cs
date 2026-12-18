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

        var settings = await _db.LibrarySettings.FirstOrDefaultAsync() ?? new LibrarySettings();
        if (!settings.IsOpenAt(DateTime.UtcNow))
            return Conflict(new { message = settings.ClosedMessage() });

        var title = input.BookTitle.Trim();
        var isbn = (input.BookIsbn ?? "").Replace("-", "").Replace(" ", "").ToUpperInvariant();

        var book = isbn == ""
            ? null
            : await _db.Books.FirstOrDefaultAsync(b => b.Isbn.Replace("-", "").Replace(" ", "") == isbn);

        // Not in the catalog yet: add it, so it shows on the admin Books page.
        // Books typed without an ISBN are skipped because the catalog needs one.
        if (book == null && isbn != "")
        {
            var author = (input.BookAuthor ?? "").Trim();
            book = new Book
            {
                Title = title,
                Author = author == "" ? "Unknown" : author,
                Isbn = isbn,
                Category = "Others",
                TotalCopies = 1,
                AvailableCopies = 1
            };
            _db.Books.Add(book);   // saved together with the borrowing below
        }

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

        var current = await _db.Borrowings.CountAsync(b => b.UserId == user.Id && b.ReturnedAt == null);
        if (current >= settings.BorrowLimit)
            return Conflict(new { message = $"You reached the borrow limit ({settings.BorrowLimit} books)." });

        _db.Borrowings.Add(new Borrowing
        {
            UserId = user.Id,
            Book = book,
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
