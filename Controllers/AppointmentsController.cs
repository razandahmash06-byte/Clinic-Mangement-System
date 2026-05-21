using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication12.Data;
using WebApplication12.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace WebApplication12.Controllers
{
    [Authorize(Roles = "Admin,Receptionist,User,Doctor")]
    public class AppointmentsController : Controller
    {
        private readonly ClinicDbContext _context;

        public AppointmentsController(ClinicDbContext context)
        {
            _context = context;
        }

        // ==========================================
        // INDEX - عرض المواعيد للمدير والموظف
        // ==========================================
        public async Task<IActionResult> Index(string searchTerm, DateTime? searchDate, int pageSize = 10, int page = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");
            var isReceptionist = User.IsInRole("Receptionist");

            var query = _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .AsQueryable();

            if (!isAdmin && !isReceptionist && User.IsInRole("Doctor"))
            {
                query = query.Where(a => a.Doctor != null && a.Doctor.UserId == userId);
            }

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(a => (a.Patient != null && a.Patient.FullName.Contains(searchTerm)) ||
                                         (a.Doctor != null && a.Doctor.FullName.Contains(searchTerm)));
            }

            if (searchDate.HasValue)
            {
                query = query.Where(a => a.Date.Date == searchDate.Value.Date);
            }

            var allAppointments = await query
                .OrderByDescending(a => a.Id)
                .ToListAsync();

            var pagedAppointments = allAppointments
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var groupedAppointments = pagedAppointments.GroupBy(a => a.Date.Date).ToList();

            ViewBag.PageSize = pageSize;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(allAppointments.Count / (double)pageSize);
            ViewBag.SearchTerm = searchTerm;
            ViewBag.SearchDate = searchDate?.ToString("yyyy-MM-dd");

            return View(groupedAppointments);
        }

        // ==========================================
        // CREATE - فتح صفحة الإضافة
        // ==========================================
        [Authorize(Roles = "Admin,Receptionist,User")]
        public async Task<IActionResult> Create()
        {
            await PrepareSelectLists();
            return View();
        }

        // ==========================================
        // CREATE POST - معالجة الحجز المبدئي وتوجيه مسار الدفع
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Receptionist,User")]
        public async Task<IActionResult> Create(Appointment appointment)
        {
            if (User.IsInRole("User"))
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var patient = await _context.Patients.FirstOrDefaultAsync(p => p.UserId == userId);

                if (patient != null)
                {
                    appointment.PatientId = patient.Id;
                }

                ModelState.Remove("PatientId");
                ModelState.Remove("Status");
            }

            if (ModelState.IsValid)
            {
                // 1. مسار الدفع النقدي (كاش): يحفظ فوراً في قاعدة البيانات
                if (appointment.PaymentMethod == "Cash")
                {
                    appointment.PaymentStatus = "Unpaid";
                    appointment.Status = "Pending";

                    _context.Appointments.Add(appointment);
                    await _context.SaveChangesAsync();

                    if (User.IsInRole("User"))
                    {
                        return RedirectToAction("UserIndex", "Dashboard");
                    }
                    return RedirectToAction(nameof(Index));
                }

                // 2. مسار الدفع الإلكتروني: لا يحفظ الآن بل يمرر البيانات للـ TempData ويفتح بوابة المحاكاة
                else if (appointment.PaymentMethod == "Online")
                {
                    TempData["DoctorId"] = appointment.DoctorId;
                    TempData["PatientId"] = appointment.PatientId;
                    TempData["AppointmentDate"] = appointment.Date.ToString("yyyy-MM-ddTHH:mm");

                    return RedirectToAction(nameof(PaymentSimulation));
                }
            }

            await PrepareSelectLists(appointment);
            return View(appointment);
        }

        // ==========================================
        // GET: صفحة محاكاة الدفع الإلكتروني والتحقق من الفاتورة
        // ==========================================
        [Authorize(Roles = "Admin,Receptionist,User")]
        public async Task<IActionResult> PaymentSimulation()
        {
            if (TempData["DoctorId"] == null)
            {
                return RedirectToAction(nameof(Create));
            }

            int doctorId = Convert.ToInt32(TempData["DoctorId"]);
            var doctor = await _context.Doctors.FindAsync(doctorId);
            ViewBag.DoctorName = doctor?.FullName ?? "الطبيب المختص";

            // تمديد بقاء الـ TempData لضمان قراءتها عند إرسال الـ Form (POST)
            TempData.Keep();

            return View();
        }

        // ==========================================
        // POST: تأكيد الدفع الحركي وحفظ الموعد نهائياً
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Receptionist,User")]
        public async Task<IActionResult> ConfirmOnlinePayment()
        {
            if (TempData["DoctorId"] == null)
            {
                return RedirectToAction(nameof(Create));
            }

            // استرجاع البيانات المحفوظة مؤقتاً لإنشاء السجل الحقيقي بعد التأكد من السداد
            var appointment = new Appointment
            {
                DoctorId = Convert.ToInt32(TempData["DoctorId"]),
                PatientId = Convert.ToInt32(TempData["PatientId"]),
                Date = Convert.ToDateTime(TempData["AppointmentDate"]),
                PaymentMethod = "Online",
                PaymentStatus = "Paid",   // المريض ضغط تأكيد السداد
                Status = "Confirmed"      // أصبح الموعد مؤكداً تلقائياً
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            // تنظيف الذاكرة المؤقتة بعد إتمام العملية بنجاح
            TempData.Clear();

            if (User.IsInRole("User"))
            {
                return RedirectToAction("UserIndex", "Dashboard");
            }
            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // EDIT - التعديل
        // ==========================================
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (appointment == null) return NotFound();

            await PrepareSelectLists(appointment);
            return View(appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Edit(int id, Appointment appointment)
        {
            if (id != appointment.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(appointment);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Appointments.Any(e => e.Id == appointment.Id)) return NotFound();
                    else throw;
                }
            }
            await PrepareSelectLists(appointment);
            return View(appointment);
        }

        // ==========================================
        // DELETE - الحذف
        // ==========================================
        [Authorize(Roles = "Admin,Receptionist")]
        public async Task<IActionResult> Delete(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null)
            {
                _context.Appointments.Remove(appointment);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // المساعدات لتجهيز القوائم
        // ==========================================
        private async Task PrepareSelectLists(Appointment appointment = null)
        {
            var patientsList = await _context.Patients.ToListAsync();
            var doctorsList = await _context.Doctors.ToListAsync();

            ViewBag.Patients = new SelectList(patientsList, "Id", "FullName", appointment?.PatientId);
            ViewBag.PatientId = new SelectList(patientsList, "Id", "FullName", appointment?.PatientId);

            ViewBag.Doctors = new SelectList(doctorsList, "Id", "FullName", appointment?.DoctorId);
            ViewBag.DoctorId = new SelectList(doctorsList, "Id", "FullName", appointment?.DoctorId);

            var statusDictionary = new Dictionary<string, string>
            {
                { "Pending", "قيد الانتظار" },
                { "Confirmed", "مؤكد" },
                { "Completed", "مكتمل" },
                { "Cancelled", "ملغي" }
            };

            var statusSelectListItems = statusDictionary.Select(s => new SelectListItem
            {
                Value = s.Key,
                Text = s.Value,
                Selected = appointment != null && appointment.Status == s.Key
            }).ToList();

            ViewBag.Statuses = new SelectList(statusSelectListItems, "Value", "Text", appointment?.Status);
            ViewBag.Status = new SelectList(statusSelectListItems, "Value", "Text", appointment?.Status);
        }
    }
}