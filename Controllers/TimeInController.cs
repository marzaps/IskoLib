// using IskoLib.Data;
// using IskoLib.Models;
// using IskoLib.Models.ViewModels;
// using Microsoft.AspNetCore.Authorization;
// using Microsoft.AspNetCore.Identity;
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.EntityFrameworkCore;

// namespace Iskolib.Controllers;

// [Authorize]
// public class TimeInController : Controller
// {
//     private readonly AppDbContext _context;
//     private readonly UserManager<ApplicationUser> _userManager;

//     public class TimeInController(AppDbContext context, UserManager<ApplicationUser> userManager)
//     {
//         _context = context;
//         _userManager = userManager;
//     }

//     // GET: TimeIn
//     public IActionResult Index()
//     {
//         // TODO: Filter by current user if Student, or show today's all-student logs if Admin
//         return View();
//     }

//     // POST: /TimeIn/CheckIn
//     [HttpPost]
//     [ValidateAntiForgeryToken]
//     public IActionResult CheckIn(string section, string? purpose)
//     {
//         // TODO: Optional cooldown check (prevent accidental double-taps, double-clicks)
//         // TODO: Validate no duplicated open visit, insert new LibraryVisti with TimeIn = DateTime.UtcNow
//         // TODO: Set TempData["Success"] and redirect to index
//         return RedirectToAction(nameof(Index));
//     }

// }