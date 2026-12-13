using VetKlinik.Models;

namespace VetKlinik.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int ClinicCount { get; set; }
        public int ActiveClinicCount { get; set; }
        public int ServiceCount { get; set; }
        public int VetCount { get; set; }
        public int PetCount { get; set; }
        public int AppointmentCount { get; set; }
        public int PendingAppointmentCount { get; set; }
        public List<Appointment> RecentAppointments { get; set; } = new();
        public List<Clinic> Clinics { get; set; } = new();
    }
}
