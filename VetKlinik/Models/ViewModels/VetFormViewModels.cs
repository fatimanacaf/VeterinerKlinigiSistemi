using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Models.ViewModels
{
    public class VetCreateViewModel
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad Soyad en az 3 karakter olmalıdır.")]
        [Display(Name = "Hekim Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon giriniz.")]
        [Display(Name = "Telefon")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Geçici şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Giriş Şifresi")]
        public string Password { get; set; } = "Vet123!";

        [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
        [Display(Name = "Bağlı Olduğu Klinik")]
        public int ClinicId { get; set; }

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Uzmanlık Alanı")]
        public string Specialty { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Kısa Özgeçmiş / Hakkında")]
        public string? Bio { get; set; }

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SelectedServiceIds { get; set; } = new();

        [Display(Name = "Varsayılan çalışma saatleri (Pzt-Cmt 09:00-17:00) otomatik eklensin")]
        public bool CreateDefaultAvailability { get; set; } = true;
    }

    public class VetEditViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100, MinimumLength = 3)]
        [Display(Name = "Hekim Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Telefon")]
        public string? PhoneNumber { get; set; }

        [Required]
        [Display(Name = "Bağlı Olduğu Klinik")]
        public int ClinicId { get; set; }

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Uzmanlık Alanı")]
        public string Specialty { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Kısa Özgeçmiş / Hakkında")]
        public string? Bio { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SelectedServiceIds { get; set; } = new();
    }

    public class VetAvailabilityPageViewModel
    {
        public Veterinarian Veterinarian { get; set; } = null!;
        public List<VetAvailability> Availabilities { get; set; } = new();
    }
}
