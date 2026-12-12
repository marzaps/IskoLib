using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize]
public class MessagesController : Controller
{
    private static readonly string[] Types = { "Suggestion", "Question", "Report a problem" };
    private static readonly string[] Statuses = { "New", "In progress", "Resolved" };

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public MessagesController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("/api/messages")]
    public async Task<IActionResult> GetMessages()
    {
        var messages = await _db.ContactMessages
            .Include(m => m.User)
            .OrderByDescending(m => m.SentAt)
            .Select(m => new
            {
                id = m.Id,
                type = m.Type,
                message = m.Message,
                studentName = m.User != null ? m.User.FullName : "Unknown student",
                studentNumber = m.User != null ? m.User.StudentNumber : "",
                createdAt = m.SentAt,
                status = m.Status
            })
            .ToListAsync();

        return Ok(messages);
    }

    // POST: /Messages/Send  (the Contact & Suggestions pop-up sends its form here)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(string type, string message)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return RedirectToAction("Login", "Account");

        if (!Types.Contains(type))
        {
            TempData["Error"] = "Please choose a valid type.";
            return RedirectToAction("Profile", "Account");
        }

        message = (message ?? string.Empty).Trim();
        if (message.Length == 0 || message.Length > 1000)
        {
            TempData["Error"] = "Please write a message (up to 1000 characters).";
            return RedirectToAction("Profile", "Account");
        }

        _db.ContactMessages.Add(new ContactMessage
        {
            UserId = userId,
            Type = type,
            Message = message
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thank you! Your message was sent.";
        return RedirectToAction("Profile", "Account");
    }

    // GET: /Messages  (admin page that lists all messages)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index(string? type, string? status, string? range, string? search)
    {
        // The three number cards always count every message
        ViewData["NewCount"] = await _db.ContactMessages.CountAsync(m => m.Status == "New");
        ViewData["InProgressCount"] = await _db.ContactMessages.CountAsync(m => m.Status == "In progress");
        ViewData["ResolvedCount"] = await _db.ContactMessages.CountAsync(m => m.Status == "Resolved");

        var query = _db.ContactMessages.Include(m => m.User).AsQueryable();

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(m => m.Type == type);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(m => m.Status == status);
        }

        // Date filter: today, the last 7 days or the last 30 days
        if (range == "today")
        {
            var from = DateTime.Today.ToUniversalTime();
            query = query.Where(m => m.SentAt >= from);
        }
        else if (range == "week")
        {
            var from = DateTime.UtcNow.AddDays(-7);
            query = query.Where(m => m.SentAt >= from);
        }
        else if (range == "month")
        {
            var from = DateTime.UtcNow.AddDays(-30);
            query = query.Where(m => m.SentAt >= from);
        }

        // Search by name, student number or message
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(m => m.Message.Contains(search)
                || (m.User != null && (m.User.FullName.Contains(search)
                                    || m.User.StudentNumber.Contains(search))));
        }

        var list = await query.OrderByDescending(m => m.SentAt).ToListAsync();

        ViewData["Type"] = type;
        ViewData["Status"] = status;
        ViewData["Range"] = range;
        ViewData["Search"] = search;
        return View(list);
    }

    // POST: /Messages/UpdateStatus  (admin changes New / In progress / Resolved)
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        if (!Statuses.Contains(status))
        {
            TempData["Error"] = "Please choose a valid status.";
            return RedirectToAction(nameof(Index));
        }

        var message = await _db.ContactMessages.FindAsync(id);
        if (message == null)
        {
            TempData["Error"] = "Message not found.";
            return RedirectToAction(nameof(Index));
        }

        message.Status = status;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Status updated.";
        return RedirectToAction(nameof(Index));
    }
}