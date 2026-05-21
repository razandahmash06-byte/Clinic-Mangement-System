using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication12.Data;
using WebApplication12.Models;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Linq;
using System.Collections.Generic;

namespace WebApplication12.Controllers
{
    [Authorize]
    public class VisitsController : Controller
    {
        private readonly ClinicDbContext _context;

        public VisitsController(ClinicDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // INDEX - عرض الزيارات
        // ==========================================
        public IActionResult Index(string searchTerm, string searchDate, int page = 1)
        {
            int pageSize = 5;
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");

            var query = _context.Visits
                .Include(v => v.Appointment).ThenInclude(a => a!.Patient)
                .Include(v => v.Appointment).ThenInclude(a => a!.Doctor)
                .AsQueryable();

            if (!isAdmin && User.IsInRole("Doctor"))
            {
                query = query.Where(v => v.Appointment != null && v.Appointment.Doctor != null && v.Appointment.Doctor.UserId == userId);
            }

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(v => (v.Appointment != null && v.Appointment.Patient != null && v.Appointment.Patient.FullName.Contains(searchTerm)) ||
                                         (isAdmin && v.Appointment != null && v.Appointment.Doctor != null && v.Appointment.Doctor.FullName.Contains(searchTerm)));
            }

            if (!string.IsNullOrEmpty(searchDate))
            {
                if (DateTime.TryParseExact(searchDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
                {
                    query = query.Where(v => v.VisitDate.Date == parsedDate.Date);
                }
            }

            int totalRecords = query.Count();
            var totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
            page = page < 1 ? 1 : page;

            var result = query.OrderByDescending(v => v.VisitDate)
                              .Skip((page - 1) * pageSize)
                              .Take(pageSize)
                              .ToList();

            ViewBag.SearchTerm = searchTerm;
            ViewBag.SearchDate = searchDate;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(result);
        }

        // ==========================================
        // CREATE - إضافة زيارة
        // ==========================================
        public IActionResult Create()
        {
            PrepareAppointmentsViewBag();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Visit visit)
        {
            ModelState.Remove("Appointment");

            if (!User.IsInRole("Admin") && User.IsInRole("Doctor"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var isOwned = _context.Appointments.Any(a => a.Id == visit.AppointmentId && a.Doctor != null && a.Doctor.UserId == userId);
                if (!isOwned) return Forbid();
            }

            if (ModelState.IsValid)
            {
                visit.VisitDate = DateTime.Now; // تعيين وقت الزيارة الآن لضبط عداد الـ 24 ساعة
                _context.Visits.Add(visit);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }

            PrepareAppointmentsViewBag(visit.AppointmentId);
            return View(visit);
        }

        // ==========================================
        // EDIT - التعديل (منطق الـ 24 ساعة)
        // ==========================================
        public IActionResult Edit(int id)
        {
            var visit = _context.Visits
                .Include(v => v.Appointment).ThenInclude(a => a!.Doctor)
                .FirstOrDefault(v => v.Id == id);

            if (visit == null) return NotFound();

            // فحص الصلاحية: هل هو أدمن؟ أم طبيب والزيارة لم يمر عليها 24 ساعة؟
            var isAdmin = User.IsInRole("Admin");
            var isDoctor = User.IsInRole("Doctor");
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isOwner = visit.Appointment?.Doctor?.UserId == userId;
            var isWithinTime = (DateTime.Now - visit.VisitDate).TotalHours <= 24;

            if (!isAdmin && !(isDoctor && isOwner && isWithinTime))
            {
                // إذا حاول الطبيب الدخول لزيارة قديمة عبر الرابط المباشر
                return Forbid();
            }

            PrepareAppointmentsViewBag(visit.AppointmentId);
            return View(visit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Visit visit)
        {
            ModelState.Remove("Appointment");

            var originalVisit = _context.Visits.AsNoTracking()
                .Include(v => v.Appointment).ThenInclude(a => a!.Doctor)
                .FirstOrDefault(v => v.Id == visit.Id);

            if (originalVisit == null) return NotFound();

            // حماية برمجية إضافية في الـ Post
            var isAdmin = User.IsInRole("Admin");
            var isWithinTime = (DateTime.Now - originalVisit.VisitDate).TotalHours <= 24;

            if (!isAdmin && !isWithinTime)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                // نحتفظ بتاريخ الزيارة الأصلي ولا نسمح بتعديله لمنع تصفير عداد الوقت
                visit.VisitDate = originalVisit.VisitDate;

                _context.Visits.Update(visit);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            PrepareAppointmentsViewBag(visit.AppointmentId);
            return View(visit);
        }

        // ==========================================
        // DELETE - الحذف (متاح للمدير فقط)
        // ==========================================
        [Authorize(Roles = "Admin")]
        public IActionResult Delete(int id)
        {
            var visit = _context.Visits.Find(id);
            if (visit != null)
            {
                _context.Visits.Remove(visit);
                _context.SaveChanges();
            }
            return RedirectToAction(nameof(Index));
        }

        // ========================================================
        // PREPARE APPOINTMENTS VIEWBAG - الدالة المحدثة لفك قيد المدير
        // ========================================================
        private void PrepareAppointmentsViewBag(int? selectedId = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");

            var appointmentsQuery = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .AsQueryable();

            if (!isAdmin && User.IsInRole("Doctor"))
            {
                appointmentsQuery = appointmentsQuery.Where(a => a.Doctor != null && a.Doctor.UserId == userId);
            }

            var rawAppointments = appointmentsQuery.ToList();

            // التعديل السحري هنا: إذا كان كمدير (isAdmin == true) يتم تجاوز شرط الـ Completed لتظهر كامل المواعيد
            var filteredList = rawAppointments
                .Where(a => isAdmin || a.Status == "Completed" || (selectedId.HasValue && a.Id == selectedId))
                .ToList();

            var displayList = filteredList.Select(a => new
            {
                Id = a.Id,
                DisplayText = $"{(a.Patient != null ? a.Patient.FullName : "مريض غير معروف")} - {a.Date:yyyy/MM/dd}"
            }).ToList();

            ViewBag.Appointments = new SelectList(displayList, "Id", "DisplayText", selectedId);
        }
    }
}