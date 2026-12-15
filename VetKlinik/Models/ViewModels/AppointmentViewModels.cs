using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;
using VetKlinik.Models.Enums;

namespace VetKlinik.Models.ViewModels
{
    public static class AppointmentUiHelper
    {
        public static bool IsCancelled(AppointmentStatus status)
            => status.ToString().StartsWith("Iptal", StringComparison.OrdinalIgnoreCase);

        public static bool IsActiveForConflict(AppointmentStatus status)
            => status != AppointmentStatus.Reddedildi && !IsCancelled(status);

        public static string GetStatusText(AppointmentStatus status) => status switch
        {
            AppointmentStatus.Bekliyor => "Onay Bekliyor",
            AppointmentStatus.Onaylandi => "Onaylandı",
            AppointmentStatus.Tamamlandi => "Tamamlandı",
            AppointmentStatus.Reddedildi => "Reddedildi",
            _ => IsCancelled(status) ? "İptal Edildi" : status.ToString()
        };

        public static string GetStatusBadgeClass(AppointmentStatus status) => status switch
        {
            AppointmentStatus.Onaylandi => "text-bg-success",
            AppointmentStatus.Bekliyor => "text-bg-warning text-dark",
            AppointmentStatus.Tamamlandi => "text-bg-primary",
            AppointmentStatus.Reddedildi => "text-bg-danger",
            _ => "text-bg-secondary"
        };
    }

    public class AppointmentCreateViewModel
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int PetId { get; set; }

        [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
        [Display(Name = "Veteriner Kliniği")]
        public int ClinicId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Display(Name = "Hizmet")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinarianId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateTime AppointmentDate { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Saat dilimi seçimi zorunludur.")]
        [Display(Name = "Saat Dilimi")]
        public string SelectedTime { get; set; } = string.Empty;

        public List<Pet> Pets { get; set; } = new();
        public List<Clinic> Clinics { get; set; } = new();
    }

    public class VetPanelIndexViewModel
    {
        public Veterinarian Veterinarian { get; set; } = null!;
        public string ActiveFilter { get; set; } = "all";
        public int PendingCount { get; set; }
        public int TodayCount { get; set; }
        public int ApprovedCount { get; set; }
        public int CompletedCount { get; set; }
        public List<Appointment> Appointments { get; set; } = new();
        public Dictionary<string, ApplicationUser> OwnersById { get; set; } = new();
    }

    public class VetExamineViewModel
    {
        public Appointment Appointment { get; set; } = null!;
        public ApplicationUser? Owner { get; set; }
        public List<Vaccination> Vaccinations { get; set; } = new();
        public List<Appointment> PastAppointments { get; set; } = new();
    }
}
