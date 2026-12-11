using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Veterinarian
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Klinik")]
        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        [Required]
        [Display(Name = "Kullanıcı Hesabı")]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Uzmanlık Alanı")]
        public string Specialty { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Hakkında")]
        public string? Bio { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
        public ICollection<VetAvailability> Availabilities { get; set; } = new List<VetAvailability>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
