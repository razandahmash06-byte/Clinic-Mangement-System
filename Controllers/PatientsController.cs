using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication12.Data;
using WebApplication12.Models;

namespace WebApplication12.Controllers
{
    public class PatientsController : Controller
    {
        private readonly ClinicDbContext _context;

        public PatientsController(ClinicDbContext context)
        {
            _context = context;
        }

        // تحديث Index لدعم البحث والباجينيشن
        public async Task<IActionResult> Index(string searchTerm, int? page, int pageSize = 5)
        {
            var query = _context.Patients.AsQueryable();

            // منطق البحث (البحث بالاسم أو رقم الهاتف)
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p => p.FullName.Contains(searchTerm) ||
                                         p.Phone.Contains(searchTerm));
            }

            int pageNumber = page ?? 1;
            int totalItems = await query.CountAsync();

            var patients = await query
                .OrderByDescending(p => p.Id) // عرض الأحدث أولاً
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // إرسال البيانات للـ View
            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.SearchTerm = searchTerm;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalItems;

            return View(patients);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Patient patient)
        {
            if (ModelState.IsValid)
            {
                _context.Patients.Add(patient);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(patient);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var patient = await _context.Patients.FindAsync(id);
            if (patient == null) return NotFound();

            return View(patient);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Patient patient)
        {
            if (id != patient.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(patient);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Patients.Any(e => e.Id == patient.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(patient);
        }
        // GET: Patients/Delete/5
        // هذه الدالة تبحث عن المريض وتعرض صفحة التأكيد أو تنفذ الحذف المباشر
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var patient = await _context.Patients
                .FirstOrDefaultAsync(m => m.Id == id);

            if (patient == null) return NotFound();

            // إذا كنت تستخدم الحذف المباشر مع رسالة تأكيد JavaScript في صفحة Index
            return await DeleteConfirmed(patient.Id);

            // أما إذا كنت تملك صفحة منفصلة للتأكيد (Delete.cshtml) فاستخدم:
            // return View(patient);
        }

        // POST: Patients/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var patient = await _context.Patients.FindAsync(id);
            if (patient != null)
            {
                // ملاحظة: تأكد أن حذف المريض لا يكسر القيود إذا كان له زيارات أو مواعيد مرتبطة
                _context.Patients.Remove(patient);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}