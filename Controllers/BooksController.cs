using Microsoft.AspNetCore.Mvc;

namespace IskoLib.Controllers
{
    public class BooksController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
    }
}