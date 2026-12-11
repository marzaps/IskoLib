using IskoLib.Data;
using IskoLib.Models;
using IskoLib.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize]
public class BorrowingController : Controller
{
    private const int MaxActiveLoans = 3;
    private const int LoanDays = 7;

    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public BorrowingController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Borrowing/Browse?q=...
    // Page listing all books, with optional search by title, author or ISBN
    public async Task<IActionResult> Browse(string? q)
    {
        var query = _context.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(b => b.Title.Contains(q) || b.Author.Contains(q) || b.Isbn.Contains(q));
        }

        ViewBag.Query = q;
        return View(await query.OrderBy(b => b.Title).ToListAsync());
    }

    // POST: /Borrowing/Borrow   (button on the Browse page, sends bookId)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Borrow(int bookId)
    {
        var userId = _userManager.GetUserId(User)!;
        var book = await _context.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null)
            return ToProfile("Error", "Book not found.");

        var error = await TryBorrowAsync(userId, book.Id, book.Isbn, book.Title, book.Author);
        return error == null
            ? ToProfile("Success", "Book borrowed.")
            : ToProfile("Error", error);
    }

    // POST: /Borrowing/Manual   (the "Enter Book Manually" form on the Profile page)
    // bookTitle is required; bookAuthor and bookIsbn are optional.
    // The date borrowed is set automatically.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Manual(ManualBorrowViewModel model)
    {
        if (!ModelState.IsValid)
            return ToProfile("Error", ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);

        var title = model.BookTitle.Trim();
        var author = string.IsNullOrWhiteSpace(model.BookAuthor) ? null : model.BookAuthor.Trim();
        var isbn = string.IsNullOrWhiteSpace(model.BookIsbn) ? null : model.BookIsbn.Trim();

        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();

        // If the ISBN is in the catalog, treat it as a normal borrow so the copy count stays right
        var catalogBook = isbn == null
            ? null
            : await _context.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Isbn == isbn);

        var error = catalogBook != null
            ? await TryBorrowAsync(userId, catalogBook.Id, catalogBook.Isbn, catalogBook.Title, catalogBook.Author)
            : await TryBorrowAsync(userId, null, isbn, title, author);

        return error == null
            ? ToProfile("Success", "Book borrowed.")
            : ToProfile("Error", error);
    }

    // POST: /Borrowing/Return
    // Admin only, so staff confirm the book was physically handed back
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Return(int id)
    {
        var now = DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var borrowing = await _context.Borrowings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        if (borrowing == null)
            return Back("Error", "Record not found.");

        var updated = await _context.Borrowings
            .Where(b => b.Id == id && b.ReturnedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.ReturnedAt, now));

        if (updated == 0)
            return Back("Error", "Already returned.");

        // Manual entries have no catalog book, so there is no copy to give back
        if (borrowing.BookId != null)
        {
            var bookId = borrowing.BookId;
            await _context.Books
                .Where(b => b.Id == bookId)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.AvailableCopies, b => b.AvailableCopies + 1));
        }

        await transaction.CommitAsync();
        return Back("Success", "Book returned.");
    }

    // Shared rules for both the catalog and manual borrow.
    // Returns an error message, or null when the borrowing was saved.
    private async Task<string?> TryBorrowAsync(string userId, int? bookId, string? isbn, string title, string? author)
    {
        var now = DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Take a copy first (catalog books only). Only succeeds if one is available,
        // and makes concurrent borrows wait on SQLite's write lock.
        if (bookId != null)
        {
            var taken = await _context.Books
                .Where(b => b.Id == bookId && b.AvailableCopies > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.AvailableCopies, b => b.AvailableCopies - 1));

            if (taken == 0)
                return "That book is not available.";
        }

        // Returning early disposes the transaction, which rolls back the copy count
        var active = await _context.Borrowings
            .Where(b => b.UserId == userId && b.ReturnedAt == null)
            .ToListAsync();

        // Match by ISBN when there is one, otherwise by title
        if (active.Any(b => isbn != null
                ? b.Isbn == isbn
                : string.Equals(b.BookTitle, title, StringComparison.OrdinalIgnoreCase)))
            return "You already borrowed this book.";
        if (active.Any(b => b.DueAt < now))
            return "Return your overdue book first.";
        if (active.Count >= MaxActiveLoans)
            return $"You can only borrow {MaxActiveLoans} books at a time.";

        _context.Borrowings.Add(new Borrowing
        {
            UserId = userId,
            BookId = bookId,
            Isbn = isbn,
            BookTitle = title,
            Author = author,
            BorrowedAt = now,
            DueAt = now.AddDays(LoanDays)
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    private IActionResult ToProfile(string key, string message)
    {
        TempData[key] = message;
        return RedirectToAction("Index", "Profile");
    }

    // Used by the admin-only Return action
    private IActionResult Back(string key, string message)
    {
        TempData[key] = message;
        return Redirect(Request.Headers.Referer.ToString() is { Length: > 0 } r ? r : "/");
    }
}