using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApplication12.Data;
using WebApplication12.Models;

var builder = WebApplication.CreateBuilder(args);

// =====================================
// 1. DATABASE (Clinic Context)
// =====================================
builder.Services.AddDbContext<ClinicDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// =====================================
// 2. IDENTITY CONFIGURATION
// =====================================
//  „  ⁄œÌ· Â–« «·ﬁ”„ ·Ìœ⁄„ «·√œÊ«— »‘ﬂ· ﬂ«„·
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // ≈⁄œ«œ«  ﬂ·„… «·„—Ê— (»‰«¡ ⁄·Ï ÿ·»ﬂ)
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 4;

    // ≈⁄œ«œ«   ”ÃÌ· «·œŒÊ·
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ClinicDbContext>()
.AddDefaultTokenProviders()
.AddRoles<IdentityRole>(); // <<<--- «·”ÿ— «·√Â„ ·Õ· „‘ﬂ· ﬂ

// =====================================
// 3. COOKIE & SESSION
// =====================================
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddSession();

// =====================================
// 4. MVC & RAZOR PAGES
// =====================================
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// =====================================
// 5. MIDDLEWARE PIPELINE
// =====================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

//  — Ì» Authentication ﬁ»· Authorization ÷—Ê—Ì Ãœ«
app.UseAuthentication();
app.UseAuthorization();

// =====================================
// 6. SEED DATA (ROLES + ADMIN)
// =====================================
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // ≈‰‘«¡ «·√œÊ«— ≈–« ·„  ﬂ‰ „ÊÃÊœ…
        string[] roleNames = { "Admin", "User" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // ≈‰‘«¡ „” Œœ„ Admin «·«› —«÷Ì
        var adminUser = await userManager.FindByNameAsync("admin");
        if (adminUser == null)
        {
            var admin = new ApplicationUser
            {
                UserName = "admin",
                Email = "admin@clinic.com", // ≈÷«›… ≈Ì„Ì· · Ã‰» »⁄÷ „‘«ﬂ· Identity
                FullName = "System Admin",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, "Admin@123");

            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }
    catch (Exception ex)
    {
        // · ”ÃÌ· √Ì Œÿ√ ÌÕœÀ √À‰«¡ ≈‰‘«¡ «·»Ì«‰«  «·√Ê·Ì…
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "ÕœÀ Œÿ√ √À‰«¡  ÂÌ∆… «·»Ì«‰«  «·√Ê·Ì… (Seed Data)");
    }
}

// =====================================
// 7. ROUTING
// =====================================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Guest}/{action=Index}/{id?}");

app.MapRazorPages();
// ›Ì «·ﬁ”„ —ﬁ„ 6 (SEED DATA) œ«Œ· Program.cs
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // √÷› "Receptionist" Â‰« ·ﬂÌ Ì „ ≈‰‘«ƒÂ ›Ì ﬁ«⁄œ… «·»Ì«‰« 
        string[] roleNames = { "Admin", "Doctor", "Receptionist", "User", "Employee" };

        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // ... »«ﬁÌ ﬂÊœ ≈‰‘«¡ «·‹ Admin «·«› —«÷Ì ...
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "ÕœÀ Œÿ√ √À‰«¡  ÂÌ∆… «·√œÊ«—");
    }
}
var supportedCultures = new[] { "en-US", "ar-EG" }; // «Œ — Àﬁ«›«   ” Œœ„ «· ﬁÊÌ„ «·„Ì·«œÌ
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture("en-US")
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);

app.UseRequestLocalization(localizationOptions);
app.Run();