using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication12.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [Required]
        // أضفنا ? لجعلها Nullable لتجنب تحذيرات CS8618
        public string? FullName { get; set; }

        public string? Specialization { get; set; }

        // أضف هذا الحقل لأن الكنترولر والـ Views يطلبونه (الأخطاء CS1061 و CS0117)
        public string? Email { get; set; }

        public string? Phone { get; set; }

        // التأكد من أن UserId نصي ليطابق معرفات Identity
        public string? UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }
    }
}