using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        public string Soyad { get; set; } = string.Empty;

        // Ornek: "Küçük Hayvan, Cerrahi"
        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(150, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        // Veterinerin giris yaptigi Identity hesabi.
        // Formdan degil, sunucu tarafinda doldurulur; bu yuzden form dogrulamasina katilmaz.
        [ValidateNever]
        public string KullaniciId { get; set; } = string.Empty;

        [ValidateNever]
        public Kullanici? Kullanici { get; set; }

        // Ekranda gostermek icin kolaylik (veritabanina kaydedilmez, cunku sadece get var).
        public string AdSoyad => Ad + " " + Soyad;

        public List<VeterinerHizmet> VeterinerHizmetler { get; set; } = new();
        public List<Musaitlik> Musaitlikler { get; set; } = new();
        public List<Randevu> Randevular { get; set; } = new();
    }
}
