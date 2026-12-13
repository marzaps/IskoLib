
using IskoLib.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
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

        return Ok(new { message = "Password changed successfully." });
    }
}

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
}
