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
                status = m.Status,
                reply = m.Reply
            })
            .ToListAsync();

        // Dates are stored in UTC, so mark them as UTC before sending
        return Ok(messages.Select(m => new
        {
            m.id, m.type, m.message, m.studentName, m.studentNumber,
            createdAt = DateTime.SpecifyKind(m.createdAt, DateTimeKind.Utc),
            m.status,
            m.reply
        }));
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
            return RedirectToAction("Index", "Profile");
        }

        message = (message ?? string.Empty).Trim();
        if (message.Length == 0 || message.Length > 1000)
        {
            TempData["Error"] = "Please write a message (up to 1000 characters).";
            return RedirectToAction("Index", "Profile");
        }

        _db.ContactMessages.Add(new ContactMessage
        {
            UserId = userId,
            Type = type,
            Message = message
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thank you! Your message was sent.";
        return RedirectToAction("Index", "Profile");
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
public async Task<IActionResult> UpdateStatus(int id, string status, string? reply)
{
    reply = reply?.Trim();
    if (reply?.Length > 1000)
    {
        return BadRequest("A reply can be up to 1000 characters.");
    }

    var validStatuses = new[] { "New", "In progress", "Resolved" };

    if (!validStatuses.Contains(status))
    {
        return BadRequest("Invalid status.");
    }

    var message = await _db.ContactMessages.FindAsync(id);

    if (message == null)
    {
        return NotFound("Message not found.");
    }

    message.Status = status;
    message.Reply = string.IsNullOrEmpty(reply) ? null : reply;

    await _db.SaveChangesAsync();

    return Json(new
    {
        success = true,
        status = message.Status
    });
}
}