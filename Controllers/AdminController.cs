using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskoLib.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Student()
    {
        return View();
    }

    public IActionResult Timein()
    {
        return View();
    }

    public IActionResult Books()
    {
        return View();
    }

    public IActionResult Borrowing()
    {
        return View();
    }

    public IActionResult Contact()
    {
        return View();
    }

    public IActionResult Settings()
    {
        return View();
    }
}
