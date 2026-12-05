using System.ComponentModel.DataAnnotations;
using IskoLib.Data;
using IskoLib.Models;
using IskoLib.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
public class SettingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public SettingsController(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // GET: /Settings
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        // First visit: create the default rules and default purposes
        var settings = await _db.LibrarySettings.FirstOrDefaultAsync();
        if (settings == null)
        {
            settings = new LibrarySettings();
            _db.LibrarySettings.Add(settings);
        }

        if (!await _db.CheckInPurposes.AnyAsync())
        {
            _db.CheckInPurposes.AddRange(
                new CheckInPurpose { Name = "Use of Study Area" },
                new CheckInPurpose { Name = "Book Borrowing" },
                new CheckInPurpose { Name = "Clearance Processing" },
                new CheckInPurpose { Name = "Research" });
        }
        await _db.SaveChangesAsync();

        var model = new SettingsPageViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            LoanPeriodDays = settings.LoanPeriodDays,
            BorrowLimit = settings.BorrowLimit,
            OpeningTime = settings.OpeningTime,
            ClosingTime = settings.ClosingTime,
            Purposes = await _db.CheckInPurposes.OrderBy(p => p.Name).ToListAsync()
        };

        return View(model);
    }

    // POST: /Settings/SaveAccount  (My Account > Save Changes)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAccount(string fullName, string email)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "Full name and email are required.";
            return RedirectToAction(nameof(Index));
        }

        fullName = fullName.Trim();
        email = email.Trim();

        if (fullName.Length > 50)
        {
            TempData["Error"] = "Full name must be 50 characters or less.";
            return RedirectToAction(nameof(Index));
        }

        if (!new EmailAddressAttribute().IsValid(email))
        {
            TempData["Error"] = "Please enter a valid email address.";
            return RedirectToAction(nameof(Index));
        }

        user.FullName = fullName;
        var result = await _userManager.UpdateAsync(user);

        // The email is also the login name, so change both together
        if (result.Succeeded && !string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            result = await _userManager.SetEmailAsync(user, email);
            if (result.Succeeded)
            {
                result = await _userManager.SetUserNameAsync(user, email);
            }
        }

        if (result.Succeeded)
        {
            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Account updated.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/ChangePassword
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
        {
            TempData["Error"] = "Please fill in the current and new password.";
            return RedirectToAction(nameof(Index));
        }

        if (newPassword != confirmPassword)
        {
            TempData["Error"] = "The new passwords do not match.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

        if (result.Succeeded)
        {
            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Password changed.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/SaveRules  (Library Rules > Save Rules)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRules(int loanPeriodDays, int borrowLimit, TimeOnly openingTime, TimeOnly closingTime)
    {
        if (loanPeriodDays < 1 || loanPeriodDays > 365 || borrowLimit < 1 || borrowLimit > 50)
        {
            TempData["Error"] = "Loan period must be 1 to 365 days and borrow limit 1 to 50 books.";
            return RedirectToAction(nameof(Index));
        }

        if (closingTime <= openingTime)
        {
            TempData["Error"] = "Please enter valid times. Closing time must be after opening time.";
            return RedirectToAction(nameof(Index));
        }

        var settings = await _db.LibrarySettings.FirstOrDefaultAsync();
        if (settings == null)
        {
            settings = new LibrarySettings();
            _db.LibrarySettings.Add(settings);
        }

        settings.LoanPeriodDays = loanPeriodDays;
        settings.BorrowLimit = borrowLimit;
        settings.OpeningTime = openingTime;
        settings.ClosingTime = closingTime;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Library rules saved.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/AddPurpose  (Check-in Purposes > Add)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPurpose(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Please type a purpose.";
            return RedirectToAction(nameof(Index));
        }

        name = name.Trim();

        if (name.Length > 60)
        {
            TempData["Error"] = "A purpose must be 60 characters or less.";
            return RedirectToAction(nameof(Index));
        }

        if (await _db.CheckInPurposes.AnyAsync(p => p.Name.ToLower() == name.ToLower()))
        {
            TempData["Error"] = "That purpose already exists.";
            return RedirectToAction(nameof(Index));
        }

        _db.CheckInPurposes.Add(new CheckInPurpose { Name = name });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Purpose added.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Settings/DeletePurpose
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePurpose(int id)
    {
        var purpose = await _db.CheckInPurposes.FindAsync(id);
        if (purpose != null)
        {
            _db.CheckInPurposes.Remove(purpose);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Purpose removed.";
        }

        return RedirectToAction(nameof(Index));
    }
}