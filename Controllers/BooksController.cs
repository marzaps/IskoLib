using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
public class BooksController : Controller
{
    // The categories in the Category dropdown
    private static readonly string[] Categories =
        { "Fiction", "Non-Fiction", "Science", "Technology", "History", "Others" };

    private readonly AppDbContext _db;

    public BooksController(AppDbContext db)
    {
        _db = db;
    }

    // GET: /Books
    public async Task<IActionResult> Index(string? search, string? category, string? titleSort, string? copiesSort)
    {
        var books = _db.Books.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            books = books.Where(b => b.Title.Contains(search)
                                  || b.Author.Contains(search)
                                  || b.Isbn.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            books = books.Where(b => b.Category == category);
        }

        // Copies sorting wins if chosen, otherwise sort by title (A-Z by default)
        books = copiesSort switch
        {
            "asc" => books.OrderBy(b => b.TotalCopies),
            "desc" => books.OrderByDescending(b => b.TotalCopies),
            _ => titleSort == "desc" ? books.OrderByDescending(b => b.Title) : books.OrderBy(b => b.Title)
        };

        ViewData["Search"] = search;
        ViewData["Category"] = category;
        ViewData["TitleSort"] = titleSort;
        ViewData["CopiesSort"] = copiesSort;

        return View(await books.ToListAsync());
    }

    // POST: /Books/Create  (the Add Book pop-up sends its form here)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Author,Isbn,Category")] Book book, int copies)
    {
        if (!Categories.Contains(book.Category))
        {
            ModelState.AddModelError(nameof(book.Category), "Please choose a valid category.");
        }

        if (copies < 0 || copies > 10000)
        {
            ModelState.AddModelError("copies", "Copies must be between 0 and 10000.");
        }

        if (await _db.Books.AnyAsync(b => b.Isbn == book.Isbn))
        {
            ModelState.AddModelError(nameof(book.Isbn), "A book with this ISBN already exists.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        // A new book starts with every copy on the shelf
        book.TotalCopies = copies;
        book.AvailableCopies = copies;

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Book added.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Books/Edit  (the Edit Book pop-up sends its form here)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Id,Title,Author,Isbn,Category")] Book book, int copies)
    {
        var existing = await _db.Books.FindAsync(book.Id);
        if (existing == null)
        {
            TempData["Error"] = "Book not found.";
            return RedirectToAction(nameof(Index));
        }

        if (!Categories.Contains(book.Category))
        {
            ModelState.AddModelError(nameof(book.Category), "Please choose a valid category.");
        }

        if (copies < 0 || copies > 10000)
        {
            ModelState.AddModelError("copies", "Copies must be between 0 and 10000.");
        }

        // Copies that are out right now cannot disappear
        var borrowedOut = existing.TotalCopies - existing.AvailableCopies;
        if (copies < borrowedOut)
        {
            ModelState.AddModelError("copies", $"Total copies cannot be below the {borrowedOut} copies currently borrowed.");
        }

        if (await _db.Books.AnyAsync(b => b.Isbn == book.Isbn && b.Id != book.Id))
        {
            ModelState.AddModelError(nameof(book.Isbn), "A book with this ISBN already exists.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ",
                ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        existing.Title = book.Title;
        existing.Author = book.Author;
        existing.Isbn = book.Isbn;
        existing.Category = book.Category;
        existing.TotalCopies = copies;
        existing.AvailableCopies = copies - borrowedOut;

        await _db.SaveChangesAsync();

        TempData["Success"] = "Book updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Books/Delete  (the trash icon sends the book's Id here)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book == null)
        {
            TempData["Error"] = "Book not found.";
            return RedirectToAction(nameof(Index));
        }

        // Do not delete a book that has borrowing history
        if (await _db.Borrowings.AnyAsync(b => b.BookId == id))
        {
            TempData["Error"] = "This book has borrowing records and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Book deleted.";
        return RedirectToAction(nameof(Index));
    }
}