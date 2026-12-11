using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels
{
    // Veterinerin randevuyu tamamlarken girdigi muayene notu formu
    public class MuayeneNotuViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Muayene Notu")]
        public string MuayeneNotu { get; set; } = string.Empty;

        // Ekranda bilgi icin gosterilir, formdan gelmez
        [ValidateNever]
        public Randevu? Randevu { get; set; }
    }
}
