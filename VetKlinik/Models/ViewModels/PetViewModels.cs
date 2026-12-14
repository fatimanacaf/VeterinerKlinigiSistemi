using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VetKlinik.Models.ViewModels
{
    public static class PetUiHelper
    {
        public static string GetAgeText(DateTime birthDate)
        {
            var today = DateTime.Today;
            if (birthDate > today) return "Yeni doğan";

            int months = (today.Year - birthDate.Year) * 12 + today.Month - birthDate.Month;
            if (today.Day < birthDate.Day) months--;
            if (months < 1) return "1 aydan küçük";

            int years = months / 12;
            int remMonths = months % 12;

            if (years == 0) return $"{remMonths} aylık";
            if (remMonths == 0) return $"{years} yaşında";
            return $"{years} yaş {remMonths} ay";
        }

        public static (string Icon, string BgColor, string TextColor) GetSpeciesStyle(string? species)
        {
            var s = (species ?? string.Empty).Trim().ToLowerInvariant();
            if (s.Contains("kedi")) return ("bi-heart-fill", "#fef3c7", "#d97706");
            if (s.Contains("köpek") || s.Contains("kopek")) return ("bi-award-fill", "#e0f2fe", "#0284c7");
            if (s.Contains("kuş") || s.Contains("kus") || s.Contains("papağan")) return ("bi-feather", "#f0fdfa", "#0f766e");
            if (s.Contains("tavşan") || s.Contains("tavsan")) return ("bi-stars", "#fce7f3", "#db2777");
            return ("bi-shield-heart", "#ede9fe", "#7c3aed");
        }
    }

    public class PetFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Species { get; set; } = "Kedi";

        [Required(ErrorMessage = "Irk zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Irk")]
        public string Breed { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime BirthDate { get; set; } = DateTime.Today.AddYears(-1);

        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [Display(Name = "Kilo (kg)")]
        public string WeightKgInput { get; set; } = "4.0";

        [StringLength(500)]
        [Display(Name = "Sağlık Notları / Alerjiler")]
        public string? Notes { get; set; }

        public string? ExistingPhotoUrl { get; set; }

        [Display(Name = "Fotoğraf Yükle (İsteğe bağlı)")]
        public IFormFile? PhotoFile { get; set; }
    }

    public class PetDetailsViewModel
    {
        public Pet Pet { get; set; } = null!;
        public List<Vaccination> Vaccinations { get; set; } = new();
        public List<Appointment> Appointments { get; set; } = new();
    }

    public class VaccineCalendarViewModel
    {
        public List<Vaccination> Overdue { get; set; } = new();
        public List<Vaccination> DueSoon { get; set; } = new();
        public List<Vaccination> UpcomingOrCompleted { get; set; } = new();
        public List<Pet> Pets { get; set; } = new();
    }
}
