using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using WebApplication12.Models;
using WebApplication12.Data;
using System.Threading.Tasks;

namespace WebApplication12.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ClinicDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ClinicDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        // ==========================================
        // LOGIN (عرض صفحة الدخول)
        // ==========================================
        public IActionResult Login()
        {
            return View();
        }

        // ==========================================
        // LOGIN (تنفيذ عملية الدخول مع توجيه الـ User)
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var result = await _signInManager.PasswordSignInAsync(email, password, true, false);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByEmailAsync(email);

                // 1. إذا كان المستخدم أدمن (مدير النظام)
                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Dashboard", "Admin");
                }

                // 2. إذا كان المستخدم دكتور 
                if (await _userManager.IsInRoleAsync(user, "Doctor"))
                {
                    return RedirectToAction("DoctorIndex", "Dashboard");
                }

                // 3. إذا كان المستخدم عادي (تم توجيهه لواجهته المخصصة بدلاً من الصفحة الرئيسية العادية)
                if (await _userManager.IsInRoleAsync(user, "User"))
                {
                    return RedirectToAction("UserIndex", "Dashboard");
                }

                // التوجيه الافتراضي لأي دور آخر
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "خطأ في البريد الإلكتروني أو كلمة المرور");
            return View();
        }

        // ==========================================
        // REGISTER (عرض صفحة التسجيل)
        // ==========================================
        public IActionResult Register()
        {
            return View();
        }

        // ==========================================
        // REGISTER (تنفيذ عملية التسجيل التلقائي كـ User)
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FullName = model.FullName,
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // 1. إسناد دور المستخدم العادي
                    string defaultRole = "User";
                    await _userManager.AddToRoleAsync(user, defaultRole);

                    // ========================================================
                    // التعديل السحري: إنشاء سجل مريض تلقائي ومربوط بالحساب الجديد
                    // ========================================================
                    var patient = new Patient
                    {
                        FullName = user.FullName,
                        UserId = user.Id, // هنا ربطنا المريض بالحساب الرقمي
                        Phone = "00000000", // قيمة افتراضية تعدل لاحقاً من البروفايل
                        Gender = "غير محدد", // قيمة افتراضية
                        BirthDate = DateTime.Today.AddYears(-20) // قيمة افتراضية (مثلاً عمره 20 سنة)
                    };

                    _context.Patients.Add(patient);
                    await _context.SaveChangesAsync();

                    // 2. تسجيل دخول المريض تلقائياً وتوجيهه للوحته فوراً بدلاً من صفحة Login
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("UserIndex", "Dashboard");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            return View(model);
        }

        // ==========================================
        // LOGOUT
        // ==========================================
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }
    }
}