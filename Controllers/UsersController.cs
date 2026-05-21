using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication12.Data;
using WebApplication12.Models;

namespace WebApplication12.Controllers
{
    public class UsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ClinicDbContext _context;

        public UsersController(UserManager<ApplicationUser> userManager, ClinicDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // --- عرض قائمة المستخدمين مع دعم البحث والتقسيم وحالة الحساب ---
        public async Task<IActionResult> Index(string searchString, int page = 1, bool viewAll = false)
        {
            var usersQuery = _userManager.Users
                .Where(u => u.Email != "admin@clinic.com")
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                usersQuery = usersQuery.Where(u => u.FullName.Contains(searchString) || u.Email.Contains(searchString));
            }

            int totalUsers = await usersQuery.CountAsync();
            int pageSize = 5;
            List<ApplicationUser> users;

            if (viewAll)
            {
                users = await usersQuery.ToListAsync();
            }
            else
            {
                users = await usersQuery
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();
            }

            ViewData["CurrentFilter"] = searchString;
            ViewData["CurrentPage"] = page;
            ViewData["TotalPages"] = (int)Math.Ceiling(totalUsers / (double)pageSize);
            ViewData["ViewAll"] = viewAll;
            ViewData["TotalCount"] = totalUsers;

            return View(users);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FullName = model.FullName,
                    IsActive = true // تفعيل الحساب تلقائياً عند الإنشاء
                };
                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "Doctor");

                    var doctor = new Doctor
                    {
                        FullName = user.FullName,
                        UserId = user.Id,
                        Specialization = "عام",
                        Email = user.Email,
                        Phone = "00000000"
                    };
                    _context.Doctors.Add(doctor);
                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            return View(model);
        }

        // --- جلب بيانات المستخدم لصفحة التعديل ---
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            ViewBag.CurrentRole = roles.FirstOrDefault() ?? "NoRole";

            return View(user);
        }

        // --- حفظ التعديلات بما في ذلك حالة الحساب والباسورد والأدوار ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ApplicationUser model, string userRole, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            // تحديث البيانات الأساسية وحالة الحساب
            user.FullName = model.FullName;
            user.Email = model.Email;
            user.UserName = model.Email;
            user.IsActive = model.IsActive; // استقبال الحالة من الـ Switch/Checkbox في الواجهة

            if (!string.IsNullOrEmpty(newPassword))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                await _userManager.ResetPasswordAsync(user, token, newPassword);
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (userRole != currentRoles.FirstOrDefault())
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, userRole);

                if (userRole == "Doctor")
                {
                    bool exists = await _context.Doctors.AnyAsync(d => d.UserId == user.Id);
                    if (!exists)
                    {
                        _context.Doctors.Add(new Doctor
                        {
                            FullName = user.FullName,
                            UserId = user.Id,
                            Specialization = "عام",
                            Email = user.Email,
                            Phone = "00000000"
                        });
                    }
                }
            }

            var updateResult = await _userManager.UpdateAsync(user);
            if (updateResult.Succeeded)
            {
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.CurrentRole = userRole;
            return View(model);
        }

        // --- دالة إضافية لتبديل حالة الحساب بضغطة زر واحدة من الجدول ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                user.IsActive = !user.IsActive; // تبديل الحالة
                await _userManager.UpdateAsync(user);
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null)
            {
                var doctorRecord = await _context.Doctors.FirstOrDefaultAsync(d => d.UserId == id);
                if (doctorRecord != null)
                {
                    _context.Doctors.Remove(doctorRecord);
                    await _context.SaveChangesAsync();
                }

                await _userManager.DeleteAsync(user);
            }
            return RedirectToAction(nameof(Index));
        }
    }
}