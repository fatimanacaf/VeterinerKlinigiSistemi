using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VetKlinik.Models.Enums;

namespace VetKlinik.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Klinik")]
        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }

        [Required]
        [Display(Name = "Evcil Hayvan")]
        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        [Required]
        [Display(Name = "Hizmet")]
        public int ServiceId { get; set; }
        public Service? Service { get; set; }

        [Required]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinarianId { get; set; }
        public Veterinarian? Veterinarian { get; set; }

        [Required]
        [Display(Name = "Randevu Başlangıç")]
        public DateTime StartDateTime { get; set; }

        [Required]
        [Display(Name = "Randevu Bitiş")]
        public DateTime EndDateTime { get; set; }

        [Display(Name = "Süre (Dakika)")]
        public int DurationMinutes { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Display(Name = "Ücret (₺)")]
        public decimal Price { get; set; }

        [Display(Name = "Durum")]
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

        [StringLength(1000)]
        [Display(Name = "Muayene Notu")]
        public string? ExaminationNote { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
