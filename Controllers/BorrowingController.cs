using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
public class BorrowingController : Controller
{
    private readonly AppDbContext _db;

    public BorrowingController(AppDbContext db)
    {
        _db = db;
    }


    [HttpGet("/api/borrowings")]
    
    public async Task<IActionResult> GetBorrowings()
{
    var borrowings = await _db.Borrowings
        .Include(b => b.User)
        .Include(b => b.Book)
        .OrderByDescending(b => b.BorrowedAt)
        .Select(b => new
        {
            id = b.Id,
            libraryId = b.User != null ? b.User.LibraryId : "",
            name = b.User != null ? b.User.FullName : "",
            book = b.BookTitle,
            isbn = b.Isbn,
            dateBorrowed = b.BorrowedAt,
            dueDate = b.DueAt,
            returnedDate = b.ReturnedAt,
            status = b.Status.ToLower()
        })
        .ToListAsync();

    Console.WriteLine("Borrowing records found: " + borrowings.Count);

    foreach (var borrowing in borrowings)
    {
        Console.WriteLine(
            $"ID: {borrowing.id}, Student: {borrowing.name}, Book: {borrowing.book}, Status: {borrowing.status}"
        );
    }

    return Ok(borrowings);
}


    // GET: /Borrowing
    public async Task<IActionResult> Index(string? search, string? status, string? sort)
    {
        var list = await _db.Borrowings
            .Include(b => b.User)
            .Include(b => b.Book)
            .ToListAsync();

        // Search by student name or Library ID
        if (!string.IsNullOrWhiteSpace(search))
        {
            list = list.Where(b =>
                (b.User?.FullName ?? "").Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (b.User?.LibraryId ?? "").Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Filter by status: Borrowed, Overdue or Returned
        if (!string.IsNullOrWhiteSpace(status))
        {
            list = list.Where(b => b.Status == status).ToList();
        }

        // Sort newest first, by Due Date or (by default) by Date Borrowed
        list = sort == "due"
            ? list.OrderByDescending(b => b.DueAt).ToList()
            : list.OrderByDescending(b => b.BorrowedAt).ToList();

        ViewData["Search"] = search;
        ViewData["Status"] = status;
        ViewData["Sort"] = sort;

        return View(list);
    }

    // POST: /Borrowing/Create  (admin issues a book to a student)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string libraryId, string isbn)
    {
        if (string.IsNullOrWhiteSpace(libraryId) || string.IsNullOrWhiteSpace(isbn))
        {
            TempData["Error"] = "Please enter the student's Library ID and the book's ISBN.";
            return RedirectToAction(nameof(Index));
        }

        var studentId = libraryId.Trim();
        var bookIsbn = isbn.Trim();

        var student = await _db.Users.FirstOrDefaultAsync(u => u.LibraryId == studentId);
        if (student == null)
        {
            TempData["Error"] = "No student found with that Library ID.";
            return RedirectToAction(nameof(Index));
        }

        var book = await _db.Books.FirstOrDefaultAsync(b => b.Isbn == bookIsbn);
        if (book == null)
        {
            TempData["Error"] = "No book found with that ISBN.";
            return RedirectToAction(nameof(Index));
        }

        if (book.AvailableCopies <= 0)
        {
            TempData["Error"] = "No copies of this book are available.";
            return RedirectToAction(nameof(Index));
        }

        var alreadyHasIt = await _db.Borrowings.AnyAsync(b =>
            b.UserId == student.Id && b.Isbn == book.Isbn && b.ReturnedAt == null);
        if (alreadyHasIt)
        {
            TempData["Error"] = "This student already borrowed this book and has not returned it.";
            return RedirectToAction(nameof(Index));
        }

        // Rules from the Settings page (defaults are used if never saved)
        var settings = await _db.LibrarySettings.FirstOrDefaultAsync() ?? new LibrarySettings();

        var currentlyBorrowed = await _db.Borrowings.CountAsync(b => b.UserId == student.Id && b.ReturnedAt == null);
        if (currentlyBorrowed >= settings.BorrowLimit)
        {
            TempData["Error"] = $"This student reached the borrow limit ({settings.BorrowLimit} books).";
            return RedirectToAction(nameof(Index));
        }

        _db.Borrowings.Add(new Borrowing
        {
            UserId = student.Id,
            BookId = book.Id,
            Isbn = book.Isbn,
            BookTitle = book.Title,
            BorrowedAt = DateTime.UtcNow,
            DueAt = DateTime.UtcNow.AddDays(settings.LoanPeriodDays)
        });

        book.AvailableCopies--;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Book issued. Due in {settings.LoanPeriodDays} days.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Borrowing/Return  (admin marks a book as returned)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var record = await _db.Borrowings.FindAsync(id);
        if (record == null)
        {
            TempData["Error"] = "Record not found.";
            return RedirectToAction(nameof(Index));
        }

        if (record.ReturnedAt != null)
        {
            TempData["Error"] = "This book was already returned.";
            return RedirectToAction(nameof(Index));
        }

        record.ReturnedAt = DateTime.UtcNow;

        // Put the copy back on the shelf
        if (record.BookId != null)
        {
            var book = await _db.Books.FindAsync(record.BookId.Value);
            if (book != null && book.AvailableCopies < book.TotalCopies)
            {
                book.AvailableCopies++;
            }
        }

        await _db.SaveChangesAsync();

        TempData["Success"] = "Book marked as returned.";
        return RedirectToAction(nameof(Index));
    }
}