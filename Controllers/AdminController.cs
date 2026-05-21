using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApplication12.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace WebApplication12.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ClinicDbContext _context;

        public AdminController(ClinicDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            // جلب أرقام الإحصائيات (هذا الجزء لا يسبب أخطاء)
            ViewBag.TotalDoctors = _context.Doctors.Count();
            ViewBag.TotalPatients = _context.Patients.Count();
            ViewBag.TotalAppointments = _context.Appointments.Count();

            // تعديل مؤقت: جلب الزيارات بدون Include لتجنب خطأ الـ Build
            // بعد نجاح Update-Database يمكنك إرجاع الـ .Include(v => v.Patient)
            ViewBag.RecentVisits = _context.Visits
                .OrderByDescending(v => v.Id)
                .Take(5)
                .ToList();

            return View();
        }
    }
}