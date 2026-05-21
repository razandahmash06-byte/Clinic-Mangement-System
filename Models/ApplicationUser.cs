using Microsoft.AspNetCore.Identity;

namespace WebApplication12.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; }
        // الحقل الجديد لحالة الحساب (True = نشط، False = معطل)
        public bool IsActive { get; set; } = true;
    }
}