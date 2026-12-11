using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Clinic
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Klinik Adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres zorunludur.")]
        [StringLength(250)]
        [Display(Name = "Adres")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon zorunludur.")]
        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        [StringLength(100)]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [Required]
        [Display(Name = "Açılış Saati")]
        public TimeSpan OpeningTime { get; set; } = new TimeSpan(9, 0, 0);

        [Required]
        [Display(Name = "Kapanış Saati")]
        public TimeSpan ClosingTime { get; set; } = new TimeSpan(19, 0, 0);

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        public ICollection<Service> Services { get; set; } = new List<Service>();
        public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    }
}
