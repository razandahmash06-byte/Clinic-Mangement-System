using System.ComponentModel.DataAnnotations;

namespace WebApplication12.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "يرجى إدخال الاسم الكامل")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "يرجى إدخال البريد الإلكتروني")]
        [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "يرجى إدخال كلمة المرور")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        // ========================================================
        // الحل الجذري: إزالة [Required] وجعل النص يقبل خطوة برمجية فارغة
        // ========================================================
        public string? Role { get; set; } = string.Empty;
    }
}