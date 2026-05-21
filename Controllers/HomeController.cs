using Microsoft.AspNetCore.Mvc;
using WebApplication12.Data;

namespace WebApplication12.Controllers
{
    public class HomeController : Controller
    {
        private readonly ClinicDbContext _context;

        public HomeController(ClinicDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            ViewBag.Doctors = _context.Doctors.Count();
            ViewBag.Patients = _context.Patients.Count();
            ViewBag.Appointments = _context.Appointments.Count();
            ViewBag.Visits = _context.Visits.Count();

            return View();
        }
    }
}