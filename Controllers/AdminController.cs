
using System.ComponentModel.DataAnnotations;
using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _db;

    public AdminController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    public IActionResult Index() => View();

    public IActionResult Student() => View();

    public IActionResult Timein() => View();

    public IActionResult Books() => View();

    public IActionResult Borrowing() => View();

    public IActionResult Contact() => View();

    public IActionResult Settings() => View();

    [HttpPost("/api/admin/password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request)
    {
        if (request == null ||
            string.IsNullOrWhiteSpace(request.CurrentPassword) ||
            string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return BadRequest(new { message = "Please complete both password fields." });
        }

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized(new { message = "Admin account not found." });

        var result = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword
        );

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = string.Join(" ", result.Errors.Select(e => e.Description))
            });
        }

        await _signInManager.RefreshSignInAsync(user);   // stay logged in
        return Ok(new { message = "Password changed successfully." });
    }

    [HttpGet("/api/admin/settings")]
    public async Task<IActionResult> GetSettings()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var rules = await _db.LibrarySettings.FirstOrDefaultAsync() ?? new LibrarySettings();

        return Ok(new
        {
            adminName = user.FullName,
            adminEmail = user.Email,
            loanDays = rules.LoanPeriodDays,
            borrowLimit = rules.BorrowLimit,
            openTime = rules.OpeningTime.ToString("HH:mm"),
            closeTime = rules.ClosingTime.ToString("HH:mm")
        });
    }

    [HttpPost("/api/admin/account")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAccount([FromBody] AdminAccountRequest request)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var name = request.AdminName.Trim();
        var email = request.AdminEmail.Trim();

        if (name.Length == 0 || name.Length > 50)
            return BadRequest(new { message = "Name must be 1 to 50 characters." });
        if (!new EmailAddressAttribute().IsValid(email))
            return BadRequest(new { message = "Please enter a valid email address." });

        var other = await _userManager.FindByEmailAsync(email);
        if (other != null && other.Id != user.Id)
            return Conflict(new { message = "That email is already used by another account." });

        // The email is also the login name, so change both together
        user.FullName = name;
        user.Email = email;
        user.UserName = email;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });

        await _signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    [HttpPost("/api/admin/rules")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveRules([FromBody] LibraryRulesRequest request)
    {
        if (request.LoanDays < 1 || request.LoanDays > 30 || request.BorrowLimit < 1 || request.BorrowLimit > 10)
            return BadRequest(new { message = "Loan period must be 1 to 30 days and borrow limit 1 to 10 books." });
        if (!TimeOnly.TryParse(request.OpenTime, out var open) ||
            !TimeOnly.TryParse(request.CloseTime, out var close) || close <= open)
            return BadRequest(new { message = "Closing time must be later than opening time." });

        var rules = await _db.LibrarySettings.FirstOrDefaultAsync();
        if (rules == null)
        {
            rules = new LibrarySettings();
            _db.LibrarySettings.Add(rules);
        }

        rules.LoanPeriodDays = request.LoanDays;
        rules.BorrowLimit = request.BorrowLimit;
        rules.OpeningTime = open;
        rules.ClosingTime = close;
        await _db.SaveChangesAsync();

        return NoContent();
    }
}

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
}

public class AdminAccountRequest
{
    public string AdminName { get; set; } = "";
    public string AdminEmail { get; set; } = "";
}

public class LibraryRulesRequest
{
    public int LoanDays { get; set; }
    public int BorrowLimit { get; set; }
    public string OpenTime { get; set; } = "";
    public string CloseTime { get; set; } = "";
}
