using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication12.Data;
using WebApplication12.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Collections.Generic;

namespace WebApplication12.Controllers
{
    [Authorize] // يتطلب تسجيل الدخول لجميع صفحات هذا الكنترولر
    public class DashboardController : Controller
    {
        private readonly ClinicDbContext _context;

        public DashboardController(ClinicDbContext context)
        {
            _context = context;
        }

        // ========================================================
        // 1. DOCTOR DASHBOARD - لوحة تحكم الطبيب
        // ========================================================
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> DoctorIndex()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var today = DateTime.Today;

            // جلب بيانات الطبيب
            var doctor = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
            if (doctor == null) return NotFound("لم يتم العثور على ملف الطبيب الخاص بك.");

            // إحصائيات اليوم الخاصة بهذا الطبيب فقط
            var todayAppointments = await _context.Appointments
                .Where(a => a.DoctorId == doctor.Id && a.Date.Date == today)
                .ToListAsync();

            ViewBag.DoctorName = doctor.FullName;
            ViewBag.TodayCount = todayAppointments.Count;

            // المرضى بانتظار الكشف (موعدهم اليوم وحالتهم لم تنتهِ بعد)
            ViewBag.PendingVisits = todayAppointments.Count(a => a.Status == "Pending" || a.Status == "Confirmed");

            // المرضى الذين تم إنهاء زيارتهم اليوم
            ViewBag.CompletedToday = todayAppointments.Count(a => a.Status == "Completed");

            // قائمة المرضى الحاليين لليوم (الجدول)
            var upcomingPatients = await _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.DoctorId == doctor.Id && a.Date.Date == today && a.Status != "Completed" && a.Status != "Cancelled")
                .Where(a => a.Patient != null)
                .OrderBy(a => a.Date)
                .ToListAsync();

            return View(upcomingPatients);
        }

        // ========================================================
        // 2. USER DASHBOARD - لوحة تحكم المريض (المستخدم العادي)
        // ========================================================
        [Authorize(Roles = "User")]
        public async Task<IActionResult> UserIndex()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var now = DateTime.Now;

            // التعديل الهام هنا: جلب سجل المريض المرتبط بهذا الحساب بشكل مباشر أولاً
            var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);

            // إذا لم يتم العثور على سجل مريض مربوط بهذا المستخدم، نرجع قائمة فارغة آمنة
            if (patient == null)
            {
                ViewBag.TotalAppointments = 0;
                ViewBag.UpcomingCount = 0;
                ViewBag.CompletedCount = 0;
                ViewBag.NextAppointment = null;
                return View(new List<Appointment>());
            }

            // جلب مواعيد المريض بالاعتماد على الـ PatientId الصريح والنظيف المضمن في السجل المستخرج
            var myAppointments = await _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .Where(a => a.PatientId == patient.Id) // تم الفلترة مباشرة بالـ Id لضمان دقة العرض الفوري
                .OrderByDescending(a => a.Date)
                .ToListAsync();

            // إحصائيات سريعة تظهر في واجهة المريض
            ViewBag.TotalAppointments = myAppointments.Count;

            // المواعيد المنتظرة (المستقبلية والتي لم تلغَ أو تكتمل)
            ViewBag.UpcomingCount = myAppointments.Count(a => a.Date >= now && (a.Status == "Pending" || a.Status == "Confirmed"));
            ViewBag.CompletedCount = myAppointments.Count(a => a.Status == "Completed");

            // الموعد القادم الأقرب والأول زمنياً
            var nextAppointment = myAppointments
                .Where(a => a.Date >= now && (a.Status == "Pending" || a.Status == "Confirmed"))
                .OrderBy(a => a.Date)
                .FirstOrDefault();

            ViewBag.NextAppointment = nextAppointment;

            return View(myAppointments);
        }
    }
}