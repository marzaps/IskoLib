
using Microsoft.AspNetCore.Mvc;

namespace IskoLib.Controllers
{
    public class ProfileController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
