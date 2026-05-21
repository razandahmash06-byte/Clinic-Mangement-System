using Microsoft.AspNetCore.Mvc;
using WebApplication12.Data;
using WebApplication12.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace WebApplication12.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DoctorsController : Controller
    {
        private readonly ClinicDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public DoctorsController(ClinicDbContext context,
                                 UserManager<ApplicationUser> userManager,
                                 RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IActionResult> Index(string searchTerm, int? page, int pageSize = 5)
        {
            // تأكد من تهيئة القيم في ViewBag لتجنب خطأ DynamicObject
            ViewBag.SearchTerm = searchTerm ?? "";
            ViewBag.SearchDate = ""; // إذا كنت لا تستخدم تاريخ في صفحة الأطباء
            ViewBag.PageSize = pageSize;
            ViewBag.CurrentPage = page ?? 1;

            var query = _context.Doctors.Include(d => d.User).AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(d => d.FullName.Contains(searchTerm) ||
                                         d.Specialization.Contains(searchTerm));
            }

            int totalItems = await query.CountAsync();
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var items = await query
                .OrderBy(d => d.FullName)
                .Skip(((page ?? 1) - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return View(items);
        }
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Doctor doctor)
        {
            if (ModelState.IsValid)
            {
                // 1. إنشاء حساب مستخدم بنفس بيانات الدكتور
                var user = new ApplicationUser
                {
                    UserName = doctor.Email, // أو أي اسم مستخدم تختاره
                    Email = doctor.Email,
                    FullName = doctor.FullName
                };

                // 2. حفظ المستخدم في جدول AspNetUsers
                var result = await _userManager.CreateAsync(user, "DefaultPassword123!");

                if (result.Succeeded)
                {
                    // 3. إعطاؤه دور "Doctor" لكي يظهر بمسمى وظيفي صحيح
                    await _userManager.AddToRoleAsync(user, "Doctor");

                    // 4. ربط سجل الدكتور بـ ID المستخدم الذي أنشئ للتو
                    doctor.UserId = user.Id;
                    _context.Doctors.Add(doctor);
                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
            }
            return View(doctor);
        }

        // --- إضافة دالة التعديل (GET) لفتح الصفحة ---
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var doctor = await _context.Doctors.Include(d => d.User).FirstOrDefaultAsync(m => m.Id == id);
            if (doctor == null) return NotFound();

            return View(doctor);
        }

        // --- إضافة دالة التعديل (POST) لحفظ البيانات ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Doctor doctor)
        {
            if (id != doctor.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(doctor);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Doctors.Any(e => e.Id == doctor.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(doctor);
        }

        // --- إضافة دالة الحذف (GET) لعرض صفحة التأكيد أو الحذف المباشر ---
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var doctor = await _context.Doctors
                .Include(d => d.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (doctor == null) return NotFound();

            // خيار 1: إذا كنت تريد الانتقال لصفحة تأكيد الحذف
            // return View(doctor);

            // خيار 2: الحذف المباشر (بما أنك وضعت Confirm في الـ JavaScript بصفحة الـ Index)
            return await DeleteConfirmed(doctor.Id);
        }

        // --- الدالة الفعلية التي تقوم بمسح البيانات من قاعدة البيانات ---
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var doctor = await _context.Doctors.FindAsync(id);
            if (doctor != null)
            {
                // 1. حذف سجل الدكتور
                _context.Doctors.Remove(doctor);

                // 2. (اختياري) إذا كنت تريد حذف حساب المستخدم المرتبط به أيضاً:
                // var user = await _userManager.FindByIdAsync(doctor.UserId);
                // if (user != null) await _userManager.DeleteAsync(user);

                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}