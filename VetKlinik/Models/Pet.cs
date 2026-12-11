using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Pet
    {
        public int Id { get; set; }

        [Required]
        public string OwnerId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Species { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Irk")]
        public string Breed { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime BirthDate { get; set; }

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double WeightKg { get; set; }

        [StringLength(260)]
        [Display(Name = "Fotoğraf")]
        public string? PhotoUrl { get; set; }

        [StringLength(500)]
        [Display(Name = "Notlar")]
        public string? Notes { get; set; }

        public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
