using IskoLib.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using IskoLib.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace IskoLib.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }


    // Central lookup of PUP Manila Colleges to their respective Programs
    private static readonly Dictionary<string, List<string>> PupCollegesAndPrograms = new()
    {
        ["CCIS"] = new() { "BS Computer Science", "BS Information Technology" },
        ["CE"]   = new() { "BS Civil Engineering", "BS Computer Engineering", "BS Electrical Engineering", "BS Electronics Engineering", "BS Industrial Engineering", "BS Mechanical Engineering" },
        ["CAF"]  = new() { "BS Accountancy", "BS Management Accounting", "BSBA Financial Management" },
        ["CBA"]  = new() { "BSBA Human Resource Management", "BSBA Marketing Management", "BS Entrepreneurship", "BS Office Administration" },
        ["CAL"]  = new() { "AB English Language Studies", "AB Filipinology", "AB Literary and Cultural Studies", "Bachelor of Performing Arts" },
        ["CSSD"] = new() { "AB History", "AB Political Science", "AB Sociology", "BS Economics", "BS Psychology" },
        ["CS"]   = new() { "BS Applied Mathematics", "BS Biology", "BS Chemistry", "BS Food Technology", "BS Mathematics", "BS Physics" },
        ["COED"] = new() { "Bachelor of Secondary Education", "Bachelor of Elementary Education", "Bachelor of Library and Information Science" },
        ["COC"]  = new() { "BA Broadcasting", "BA Communication Research", "BA Journalism", "AB Advertising and Public Relations" },
        ["CTHTM"] = new() { "BS Hospitality Management", "BS Tourism Management" }
    };

     // GET: /Account/SignUp
    [HttpGet]
    public IActionResult SignUp()
    {
        return View(new SignUpViewModel());
    }

    // POST: /Account/SignUp
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SignUp(SignUpViewModel model)
    {
        // 1. Did the form pass the rules in SignUpViewModel?
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // 2. Build the new account from the three boxes on the Sign up page
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            LibraryId = await GenerateLibraryIdAsync()
        };

        // 3. Ask Identity to save it (it hashes the password for us)
        var result = await _userManager.CreateAsync(user, model.Password);

        // 4. If it worked, log them in and send them to the Registration form
        if (result.Succeeded)
        {
            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Register");
        }

        // 5. If it failed (weak password, email already used), show the errors
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }
    
    // GET: /Account/Register
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Register()
    {
        // Who is logged in right now?
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login");
        }

        // Prefill the form with what we already know
        var model = new RegisterViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            StudentNumber = user.StudentNumber,
            YearLevel = user.YearLevel,
            College = user.College,
            Program = user.Program
        };

        PopulateDropdowns(model);
        return View(model);
    }

    // POST: /Account/Register
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login");
        }

        // Check that the chosen Program really belongs to the chosen College
        if (!PupCollegesAndPrograms.TryGetValue(model.College ?? string.Empty, out var programs)
            || !programs.Contains(model.Program))
        {
            ModelState.AddModelError(nameof(model.Program), "Please choose a program that belongs to your college.");
        }

        if (!ModelState.IsValid)
        {
            PopulateDropdowns(model);
            return View(model);
        }

        // Student ID must not be used by another account
        var studentIdTaken = await _userManager.Users
            .AnyAsync(u => u.StudentNumber == model.StudentNumber && u.Id != user.Id);
        if (studentIdTaken)
        {
            ModelState.AddModelError(nameof(model.StudentNumber), "That Student ID is already registered.");
            PopulateDropdowns(model);
            return View(model);
        }

        // Save the student details onto the logged-in account
        user.FullName = model.FullName;
        user.StudentNumber = model.StudentNumber;
        user.YearLevel = model.YearLevel;
        user.Program = model.Program;
        user.College = model.College ?? string.Empty;

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            return RedirectToAction("Index", "Profile");
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        PopulateDropdowns(model);
        return View(model);
    }

    
    // GET: /Account/Profile
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login");
        }

        // No Library ID yet? They still need to finish the Registration form
        if (string.IsNullOrEmpty(user.StudentNumber))
        {
            return RedirectToAction("Register");
        }

        var model = new ProfileViewModel
        {
            FullName = user.FullName,
            LibraryId = user.LibraryId,
            StudentNumber = user.StudentNumber,
            YearLevel = user.YearLevel,
            College = user.College,
            Program = user.Program,
            Email = user.Email ?? string.Empty
        };

        model.Programs = PupCollegesAndPrograms
            .SelectMany(kvp => kvp.Value.Select(p => new SelectListItem
            {
                Value = p,
                Text = p,
                Group = new SelectListGroup { Name = kvp.Key }
            }))
            .ToList();

        return View(model);
    }

    // POST: /Account/EditAccount  (Profile page > Edit Account pop-up)
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAccount(string email, string program, string yearLevel, string? currentPassword, string? newPassword, string? confirmPassword)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login");
        }

        email = (email ?? string.Empty).Trim();
        program = (program ?? string.Empty).Trim();
        yearLevel = (yearLevel ?? string.Empty).Trim();

        if (!new EmailAddressAttribute().IsValid(email))
        {
            TempData["Error"] = "Please enter a valid email address.";
            return RedirectToAction("Index", "Profile");
        }

        // The College comes from the Program, so check that the Program exists
        var college = PupCollegesAndPrograms
            .FirstOrDefault(c => c.Value.Contains(program)).Key;
        if (college == null)
        {
            TempData["Error"] = "Please choose a valid program.";
            return RedirectToAction("Index", "Profile");
        }

        if (yearLevel.Length == 0 || yearLevel.Length > 20)
        {
            TempData["Error"] = "Please enter your year and section.";
            return RedirectToAction("Index", "Profile");
        }

        // Is another account already using this email?
        var other = await _userManager.FindByEmailAsync(email);
        if (other != null && other.Id != user.Id)
        {
            TempData["Error"] = "That email is already used by another account.";
            return RedirectToAction("Index", "Profile");
        }

        // Password is optional: blank means keep the current one
        if (!string.IsNullOrEmpty(newPassword))
        {
            if (string.IsNullOrEmpty(currentPassword))
            {
                TempData["Error"] = "Please enter your current password to set a new one.";
                return RedirectToAction("Index", "Profile");
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "The new passwords do not match.";
                return RedirectToAction("Index", "Profile");
            }

            var pw = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!pw.Succeeded)
            {
                TempData["Error"] = string.Join(" ", pw.Errors.Select(e => e.Description));
                return RedirectToAction("Index", "Profile");
            }
        }

        user.Program = program;
        user.College = college;
        user.YearLevel = yearLevel;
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

        return RedirectToAction("Index", "Profile");
    }
    
    
    // GET: /Account/Login
    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginViewModel());
    }

    // POST: /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        // 1. Did the form pass the rules in LoginViewModel?
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // 2. Ask Identity to check the email and password
        var result = await _signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        // 3. If correct, they are logged in
        if (result.Succeeded)
        {
            // Find who just logged in and check their role
            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
            {
                // Admins go to the admin dashboard
                return RedirectToAction("Index", "Admin");
            }

            // Students who already have a Library ID go to their Profile
            if (user != null && !string.IsNullOrEmpty(user.StudentNumber))
            {
                return RedirectToAction("Index", "Profile");
            }

            // Others still need to finish the Registration form
            return RedirectToAction("Register");
        }

        // 4. If wrong, show one general error (don't say which part was wrong)
        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(model);
    }

    // POST: /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }


    // Makes an ID like LIB-4821-0937 and checks that nobody else has it
    private async Task<string> GenerateLibraryIdAsync()
    {
        string id;
        do
        {
            var part1 = Random.Shared.Next(0, 10000);
            var part2 = Random.Shared.Next(0, 10000);
            id = $"LIB-{part1:D4}-{part2:D4}";
        }
        while (await _userManager.Users.AnyAsync(u => u.LibraryId == id));

        return id;
    }


    private static void PopulateDropdowns(RegisterViewModel model)
    {
        model.Colleges = PupCollegesAndPrograms.Keys
            .Select(c => new SelectListItem { Value = c, Text = c })
            .ToList();

        // Fixed: loop over the whole dictionary, not just the Keys
        model.Programs = PupCollegesAndPrograms
            .SelectMany(kvp => kvp.Value.Select(p => new SelectListItem
            {
                Value = p,
                Text = p,
                Group = new SelectListGroup { Name = kvp.Key }
            }))
            .ToList();
    }
}
