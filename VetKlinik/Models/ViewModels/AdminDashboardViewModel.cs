using VetKlinik.Models;

namespace VetKlinik.Models.ViewModels
{
    public class TopServiceStatItem
    {
        public string ServiceName { get; set; } = string.Empty;
        public string ClinicName { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Revenue { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int ClinicCount { get; set; }
        public int ActiveClinicCount { get; set; }
        public int ServiceCount { get; set; }
        public int VetCount { get; set; }
        public int PetCount { get; set; }
        public int AppointmentCount { get; set; }
        public int PendingAppointmentCount { get; set; }
        public decimal CompletedRevenue { get; set; }
        public decimal ProjectedRevenue { get; set; }

        public List<string> ClinicChartLabels { get; set; } = new();
        public List<int> ClinicChartCounts { get; set; } = new();
        public List<string> StatusChartLabels { get; set; } = new();
        public List<int> StatusChartCounts { get; set; } = new();
        public List<TopServiceStatItem> TopServices { get; set; } = new();

        public List<Appointment> RecentAppointments { get; set; } = new();
        public List<Clinic> Clinics { get; set; } = new();
    }
}
