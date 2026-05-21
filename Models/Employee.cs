namespace WebApplication12.Models
{
    public class Employee
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string Phone { get; set; }
        public decimal Salary { get; set; }

        public ICollection<Appointment> Appointments { get; set; }
    }
}
