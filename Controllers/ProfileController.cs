using IskoLib.Data;
using IskoLib.Models;
using IskoLib.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController (
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager
        )
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var visits = await _context.LibraryVisits.AsNoTracking()
                .Where(v => v.UserId == user.Id)
                .OrderByDescending(v => v.TimeIn)
                .ToListAsync();

            var loans = await _context.Borrowings.AsNoTracking()
                .Where(b => b.UserId == user.Id)
                .OrderByDescending(b => b.BorrowedAt)
                .ToListAsync();

            var messages = await _context.ContactMessages.AsNoTracking()
                .Where(m => m.UserId == user.Id)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            // Program choices, grouped by college
            var programs = AccountController.PupCollegesAndPrograms
                .SelectMany(c =>
                {
                    var group = new SelectListGroup { Name = c.Key };
                    return c.Value.Select(p => new SelectListItem { Value = p, Text = p, Group = group });
                })
                .ToList();

            var phNow = DateTime.UtcNow.AddHours(8); // Philippine Time
            var monthStartUtc = new DateTime(phNow.Year, phNow.Month, 1).AddHours(-8); // Convert to UTC

            return View(new ProfileViewModel
            {
                FullName = user.FullName,
                LibraryId = user.LibraryId,
                StudentNumber = user.StudentNumber,
                YearLevel = user.YearLevel,
                College = user.College,
                Program = user.Program,
                Email = user.Email ?? string.Empty,

                TotalVisits = visits.Count,
                VisitsThisMonth = visits.Count(v => v.TimeIn >= monthStartUtc),
                TotalBorrowed = loans.Count,
                CurrentlyBorrowed = loans.Count(b => b.ReturnedAt == null),
                IsTimedIn = visits.Any(v => v.TimeOut == null),

                Loans = loans.Take(5).ToList(),
                Visits = visits.Take(10).ToList(),

                Messages = messages.Take(5).ToList(),
                Programs = programs
            });
        }

        // POST: /Profile/UpdateAccount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAccount(EditAccountViewModel model)
        {
            if (!ModelState.IsValid) 
                return Fail(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
            
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var email = model.Email.Trim();

            var other = await _userManager.FindByEmailAsync(email);
            if (other != null && other.Id != user.Id)
                return Fail("An account with that email already exists.");

            // The college follows from the program. Blank keeps the current one.
            var program = model.Program?.Trim();
            string? college = null;
            if (!string.IsNullOrEmpty(program))
            {
                college = AccountController.PupCollegesAndPrograms
                    .FirstOrDefault(c => c.Value.Contains(program)).Key;
                if (college == null)
                    return Fail("Please choose a program from the list.");
            }

            // Password next, so nothing else is saved if it fails
            if (!string.IsNullOrEmpty(model.NewPassword))
            {
                if (string.IsNullOrEmpty(model.CurrentPassword))
                    return Fail("Current password is required to change your password.");

                var pw = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
                if (!pw.Succeeded)
                    return Fail(pw.Errors.First().Description);
            }

            // The username is the email address at registration, so keep the two in sync
            if (string.Equals(user.UserName, user.Email, StringComparison.OrdinalIgnoreCase))
                user.UserName = email;
                user.Email = email;

            if (college != null)
            {
                user.Program = program!;
                user.College = college;
            }
            if (!string.IsNullOrWhiteSpace(model.YearSection)) user.YearLevel = model.YearSection.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return Fail(result.Errors.First().Description);
            
            // A password or username change invalidates the login cookie; refreshes so they stay logged in
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Account changes saved.";
            return RedirectToAction(nameof(Index));
        }

        private IActionResult Fail(string message)
        {
            TempData["Error"] = message;
            return RedirectToAction(nameof(Index));
        }
        
    }
}