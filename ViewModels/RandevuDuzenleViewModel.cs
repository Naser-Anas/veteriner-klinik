using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels
{
    // Uyenin randevusunun tarih/saatini degistirme formu (veteriner ve hizmet ayni kalir)
    public class RandevuDuzenleViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Yeni Tarih")]
        public DateOnly Tarih { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Yeni Saat")]
        public TimeOnly Saat { get; set; }

        // Sadece ekranda bilgi olarak gosterilir, formdan gelmez
        [ValidateNever]
        public Randevu? Randevu { get; set; }
    }
}
