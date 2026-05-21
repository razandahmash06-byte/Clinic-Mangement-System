using Microsoft.AspNetCore.Mvc;

namespace WebApplication12.Controllers
{
    public class GuestController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}