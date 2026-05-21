using System.ComponentModel.DataAnnotations;

namespace WebApplication12.Models
{
    public class Visit
    {
        public int Id { get; set; }

        // ربط الزيارة بالموعد
        [Required(ErrorMessage = "يرجى اختيار الموعد")]
        public int AppointmentId { get; set; }

        // علامة الاستفهام هنا تعني أن الكائن "اختياري" أثناء الإدخال
        // وهذا يمنع فشل الـ ModelState.IsValid
        public virtual Appointment? Appointment { get; set; }

        [Required(ErrorMessage = "يرجى كتابة التشخيص")]
        public string? Diagnosis { get; set; } // أضفنا ? هنا أيضاً للأمان

        public string? Notes { get; set; }

        [Required]
        public DateTime VisitDate { get; set; } = DateTime.Now;
    }
}