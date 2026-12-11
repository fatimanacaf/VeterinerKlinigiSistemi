using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Vaccination
    {
        public int Id { get; set; }

        [Required]
        public int PetId { get; set; }
        public Pet? Pet { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Aşı Adı")]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime DateAdministered { get; set; }

        [DataType(DataType.Date)]
          [Display(Name = "Bir Sonraki Doz Tarihi")]
        public DateTime? NextDueDate { get; set; }

        [StringLength(400)]
        [Display(Name = "Notlar")]
        public string? Notes { get; set; }
    }
}
