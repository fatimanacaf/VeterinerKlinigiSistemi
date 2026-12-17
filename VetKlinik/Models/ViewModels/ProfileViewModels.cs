using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.ViewModels
{
    public class ProfileUpdateInput
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad Soyad 3-100 karakter arasında olmalıdır.")]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon Numarası")]
        public string? PhoneNumber { get; set; }
    }

    public class PasswordChangeInput
    {
        [Required(ErrorMessage = "Mevcut şifreniz zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifre")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Yeni şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni şifre tekrarı zorunludur.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Yeni şifreler birbiriyle eşleşmiyor.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre (Tekrar)")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }

    public class ProfileStatCard
    {
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = "0";
        public string Icon { get; set; } = "bi-activity";
        public string BgColor { get; set; } = "#f0fdfa";
        public string TextColor { get; set; } = "#0f766e";
    }

    public class ProfilePageViewModel
    {
        public string Email { get; set; } = string.Empty;
        public string RoleLabel { get; set; } = "Üye";
        public string RoleBadgeClass { get; set; } = "vet-role-badge-member";
        public string? SecondaryInfo { get; set; }

        public ProfileUpdateInput Profile { get; set; } = new();
        public PasswordChangeInput Password { get; set; } = new();
        public List<ProfileStatCard> Stats { get; set; } = new();
    }
}
