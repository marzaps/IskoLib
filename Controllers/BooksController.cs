using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize]
public class BooksController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public BooksController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Books/Index
    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        var books = await _context.Books
            .OrderBy(b => b.Title)
            .ToListAsync();

        ViewData["InitialQuery"] = q;
        return View(books);
    }

    // POST: /Books/Borrow
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Borrow([FromBody] BorrowBookRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(new { message = "Invalid book selection." });

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized(new { message = "Please log in first." });

        var settings = await _context.LibrarySettings.FirstOrDefaultAsync() ?? new LibrarySettings();

        // Check active borrow limit
        var currentlyBorrowed = await _context.Borrowings
            .CountAsync(b => b.UserId == user.Id && b.ReturnedAt == null);

        if (currentlyBorrowed >= settings.BorrowLimit)
            return BadRequest(new { message = $"You have reached the borrow limit ({settings.BorrowLimit} books)." });

        var cleanIsbn = (request.Isbn ?? string.Empty).Trim();
        var cleanTitle = request.Title.Trim();

        // Match an existing book in the local catalog if available
        Book? catalogBook = null;
        if (!string.IsNullOrEmpty(cleanIsbn))
        {
            catalogBook = await _context.Books.FirstOrDefaultAsync(b => b.Isbn == cleanIsbn);
        }
        catalogBook ??= await _context.Books
            .FirstOrDefaultAsync(b => b.Title.ToLower() == cleanTitle.ToLower());

        if (catalogBook != null)
        {
            if (catalogBook.AvailableCopies <= 0)
                return BadRequest(new { message = "No copies of this book are currently available." });

            var alreadyHasIt = await _context.Borrowings.AnyAsync(b =>
                b.UserId == user.Id && b.BookId == catalogBook.Id && b.ReturnedAt == null);

            if (alreadyHasIt)
                return BadRequest(new { message = "You already borrowed this book and have not returned it." });

            catalogBook.AvailableCopies--;
        }

        _context.Borrowings.Add(new Borrowing
        {
            UserId = user.Id,
            BookId = catalogBook?.Id,
            Isbn = !string.IsNullOrEmpty(cleanIsbn) ? cleanIsbn : (catalogBook?.Isbn ?? string.Empty),
            BookTitle = catalogBook?.Title ?? cleanTitle,
            BorrowedAt = DateTime.UtcNow,
            DueAt = DateTime.UtcNow.AddDays(settings.LoanPeriodDays)
        });

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Book borrowed successfully!",
            dueDate = DateTime.UtcNow.AddHours(8).AddDays(settings.LoanPeriodDays).ToString("MMM dd, yyyy")
        });
    }

// POST: /Books/BorrowManual (from Profile page manual entry form)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BorrowManual(string bookTitle, string? bookAuthor, string? bookIsbn)
    {
        if (string.IsNullOrWhiteSpace(bookTitle))
        {
            TempData["Error"] = "Please enter a book title.";
            return RedirectToAction("Index", "Profile");
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var settings = await _context.LibrarySettings.FirstOrDefaultAsync() ?? new LibrarySettings();
        var currentlyBorrowed = await _context.Borrowings
            .CountAsync(b => b.UserId == user.Id && b.ReturnedAt == null);

        if (currentlyBorrowed >= settings.BorrowLimit)
        {
            TempData["Error"] = $"You reached the borrow limit ({settings.BorrowLimit} books).";
            return RedirectToAction("Index", "Profile");
        }

        _context.Borrowings.Add(new Borrowing
        {
            UserId = user.Id,
            Isbn = (bookIsbn ?? string.Empty).Trim(),
            BookTitle = bookTitle.Trim(),
            BorrowedAt = DateTime.UtcNow,
            DueAt = DateTime.UtcNow.AddDays(settings.LoanPeriodDays)
        });

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Borrowed \"{bookTitle.Trim()}\".";
        return RedirectToAction("Index", "Profile");
    }
    public class BorrowBookRequest
    {
        public string? OlKey { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Author { get; set; }
        public string? Isbn { get; set; }
    }
}