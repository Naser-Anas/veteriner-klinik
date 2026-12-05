using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models
{
    // Identity'nin hazir kullanici sinifini (e-posta, sifre hash'i vb.) genisletiyoruz.
    // Sadece Ad ve Soyad alanlarini ekliyoruz; geri kalan her sey IdentityUser'dan gelir.
    public class Kullanici : IdentityUser
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        public string Soyad { get; set; } = string.Empty;

        // Bir kullanicinin (hayvan sahibinin) birden fazla hayvani olabilir.
        public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new();
    }
}
