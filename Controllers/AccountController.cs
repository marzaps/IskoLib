// using IskoLib.Models.ViewModels; // References RegisterViewModel
// using Microsoft.AspNetCore.Mvc;
// using Microsoft.AspNetCore.Mvc.Rendering;
// using SQLitePCL;

// namespace IskoLib.Controllers;

// public class AccountController : Controller
// {
//     // Central lookup of PUP Manila Colleges to their respective Programs
//     private static readonly Dictionary<string, List<string>> PupCollegesAndPrograms = new()
//     {
//         ["CCIS"] = new() { "BS Computer Science", "BS Information Technology" },
//         ["CE"]   = new() { "BS Civil Engineering", "BS Computer Engineering", "BS Electrical Engineering", "BS Electronics Engineering", "BS Industrial Engineering", "BS Mechanical Engineering" },
//         ["CAF"]  = new() { "BS Accountancy", "BS Management Accounting", "BSBA Financial Management" },
//         ["CBA"]  = new() { "BSBA Human Resource Management", "BSBA Marketing Management", "BS Entrepreneurship", "BS Office Administration" },
//         ["CAL"]  = new() { "AB English Language Studies", "AB Filipinology", "AB Literary and Cultural Studies", "Bachelor of Performing Arts" },
//         ["CSSD"] = new() { "AB History", "AB Political Science", "AB Sociology", "BS Economics", "BS Psychology" },
//         ["CS"]   = new() { "BS Applied Mathematics", "BS Biology", "BS Chemistry", "BS Food Technology", "BS Mathematics", "BS Physics" },
//         ["COED"] = new() { "Bachelor of Secondary Education", "Bachelor of Elementary Education", "Bachelor of Library and Information Science" },
//         ["COC"]  = new() { "BA Broadcasting", "BA Communication Research", "BA Journalism", "AB Advertising and Public Relations" },
//         ["CTHTM"] = new() { "BS Hospitality Management", "BS Tourism Management" }
//     };

//     // TODO:
//     // GET: /Account/Register
//     // Initializes RegisterViewModel
//     [HttpGet]
//     public IActionResult Register()
//     {
//         var model = new RegisterViewModel();
//         PopulateDropdowns(model);
//         return View(model);
//     }

//     [HttpPost]
//     [ValidateAntiForgeryToken]
//     public IActionResult Register(RegisterViewModel model)
//     {
//         if (!ModelState.IsValid)
//         {
//             PopulateDropdowns(model);
//             return View(model);
//         }

//         // TODO: Wire up Identity UserManager registration later
//         PopulateDropdowns(model);
//         return View(model);
//     }

//     private static void PopulateDropdowns(RegisterViewModel model)
//     {
//         model.Colleges = PupCollegesAndPrograms.Keys
//             .Select(c => new SelectListItem { Value = c, Text = c })
//             .ToList();

//         model.Programs = PupCollegesAndPrograms.Keys
//             .SelectMany(kvp => kvp.Value.Select(p => new SelectListItem
//             {
//                 Value = p,
//                 Text = p,
//                 Group = new SelectListGroup { Name = kvp.Key }
//             }))
//             .ToList();
//     }
// }     