using System.Security.Cryptography;
using IskoLib.Data;
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
[Route("api/students")]
[ApiController]
public class StudentsApiController : ControllerBase
{
    private readonly AppDbContext _db;

    private readonly UserManager<ApplicationUser> _userManager;

    public StudentsApiController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET: /api/students
    [HttpGet]
    public async Task<IActionResult> GetStudents()
    {
        var students = await _db.Users
            .Where(u => u.StudentNumber != "" && u.StudentNumber != "ADMIN")
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                id = u.Id,
                libraryId = u.LibraryId,
                name = u.FullName,
                studentNumber = u.StudentNumber,
                college = u.College,
                program = u.Program,
                yearSection = u.YearLevel,
                email = u.Email
            })
            .ToListAsync();

        return Ok(students);
    }

    // POST: /api/students/{id}/reset-password
    // For a student who forgot their password. Check their school ID first.
    [HttpPost("{id}/reset-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
            return NotFound(new { message = "Student not found." });
        if (await _userManager.IsInRoleAsync(user, "Admin"))
            return BadRequest(new { message = "Admin passwords cannot be reset here." });

        var password = CreateTemporaryPassword();

        // Only the hashed password is stored. Updating the security stamp
        // saves it and signs the student out of older sessions.
        user.PasswordHash = _userManager.PasswordHasher.HashPassword(user, password);
        var result = await _userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = "Could not reset the password. Please try again." });

        return Ok(new { password });
    }

    // 10 random characters with every kind the password rules require.
    // Look-alikes such as O/0 and l/1 are left out.
    private static string CreateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnpqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%*?";

        var chars = new List<char>();
        foreach (var set in new[] { upper, lower, digits, symbols })
            chars.Add(set[RandomNumberGenerator.GetInt32(set.Length)]);

        while (chars.Count < 10)
        {
            const string all = upper + lower + digits;
            chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
        }

        var result = chars.ToArray();
        RandomNumberGenerator.Shuffle<char>(result);
        return new string(result);
    }
}