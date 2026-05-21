using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication12.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        // ===== Appointment Date =====
        [Required(ErrorMessage = "يرجى تحديد التاريخ والوقت")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Appointment Date")]
        public DateTime Date { get; set; }

        // ===== Status =====
        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        // ===== NEW: Payment Fields (حقول الدفع الجديدة وآمنة 100%) =====
        [Required(ErrorMessage = "يرجى اختيار طريقة الدفع")]
        [StringLength(50)]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "Cash"; // القيمة الافتراضية للمواعيد القديمة والجديدة

        [Required]
        [StringLength(50)]
        [Display(Name = "Payment Status")]
        public string PaymentStatus { get; set; } = "Unpaid"; // تبدأ الحالة دائماً بغير مدفوع حتى يتم السداد

        // ===== Doctor =====
        [Required]
        [Display(Name = "Doctor")]
        public int DoctorId { get; set; }

        public Doctor? Doctor { get; set; }

        // ===== Patient =====
        [Required]
        [Display(Name = "Patient")]
        public int PatientId { get; set; }

        public Patient? Patient { get; set; }

        // ===== Employee =====
        [Display(Name = "Employee")]
        public int? EmployeeId { get; set; }

        public Employee? Employee { get; set; }

        // ===== Visit =====
        public Visit? Visit { get; set; }
    }
}