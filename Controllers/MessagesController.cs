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

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public MessagesController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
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
    public async Task<IActionResult> Index(string? type, string? search)
    {
        var query = _db.ContactMessages.Include(m => m.User).AsQueryable();

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(m => m.Type == type);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(m => m.Message.Contains(search)
                                  || (m.User != null && m.User.FullName.Contains(search)));
        }

        var list = await query.OrderByDescending(m => m.SentAt).ToListAsync();

        ViewData["Type"] = type;
        ViewData["Search"] = search;
        return View(list);
    }
}