using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Iskolib.Controllers;

[Authorize]
public class TimeInController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TimeInController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public static readonly string[] Reasons =
    {
        "Use of Study Area",
        "Book Borrowing",
        "Clearance Processing",
        "Research"
    };

    public const string OtherReason = "Other/s";

    // POST: /TimeIn/CheckIn

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(string? purpose, string? otherReason)
    {
        purpose = purpose?.Trim();
        otherReason = otherReason?.Trim();

        string reason;
        if (purpose == OtherReason)
        {
            // Saved as "Others: <text>"
            // 112 characters of text + 8 for the prefix fits the 120-character column
            if (string.IsNullOrWhiteSpace(otherReason) || otherReason.Length > 112)
                return ToProfile("Error", "Please specify your reason.");
            reason = $"Others: {otherReason}";

        }
        else if (purpose != null && Reasons.Contains(purpose))
        {
            reason = purpose;
        }
        else
        {
            return ToProfile("Error", "Choose a reason for your visit");
        }

        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();

        var rules = await _context.LibrarySettings.FirstOrDefaultAsync() ?? new LibrarySettings();
        if (!rules.IsOpenAt(DateTime.UtcNow))
            return ToProfile("Error", rules.ClosedMessage());

        // There is no Time Out button, so close any earlier open visit first.
        // The database allows only one open visit per student.
        var closedAt = DateTime.UtcNow;
        await _context.LibraryVisits
            .Where(v => v.UserId == userId && v.TimeOut == null)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.TimeOut, closedAt));

        _context.LibraryVisits.Add(new LibraryVisit
        {
            UserId = userId,
            Purpose = reason
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return ToProfile("Error", "Failed to time in. Please try again.");
        }


        return ToProfile("Success", "You have successfully timed in.");
    }

    // POST: /TimeIn/CheckOut
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut()
    {
        var userId = _userManager.GetUserId(User);
        var now = DateTime.UtcNow;

        var updated  = await _context.LibraryVisits
            .Where(v => v.UserId == userId && v.TimeOut == null)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.TimeOut, now));

        return updated > 0
            ? ToProfile("Success", "You have successfully timed out.")
            : ToProfile("Error", "You are not currently timed in.");

    }
    private IActionResult ToProfile(string key, string message)
    {
        TempData[key] = message;
        return RedirectToAction("Index", "Profile");
    }

}