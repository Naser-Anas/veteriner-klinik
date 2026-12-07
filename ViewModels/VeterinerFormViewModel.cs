using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels
{
    // Admin'in veteriner ekleme/duzenleme formu.
    // Formda hem veteriner bilgileri, hem giris hesabi (e-posta, sifre),
    // hem de verebildigi hizmetler (checkbox) var. Bu yuzden entity yerine ViewModel kullaniyoruz.
    public class VeterinerFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(150, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        // Veterinerin giris yapacagi e-posta (sadece eklerken kullanilir)
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "Giriş E-postası")]
        public string? Eposta { get; set; }

        [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Giriş Şifresi")]
        public string? Sifre { get; set; }

        // Isaretlenen hizmetlerin Id'leri (checkbox'lar bu listeye baglanir)
        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SeciliHizmetIdleri { get; set; } = new();

        // Formda checkbox olarak gosterilecek tum hizmetler (formdan geri gelmez, dogrulanmaz)
        [ValidateNever]
        public List<Hizmet> TumHizmetler { get; set; } = new();
    }
}
