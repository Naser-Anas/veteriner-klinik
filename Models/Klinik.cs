using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Projede tek bir klinik var; admin bilgilerini duzenleyebilir.
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(250, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20)]
        public string Telefon { get; set; } = string.Empty;

        // TimeOnly: sadece saat bilgisi (tarih yok). Ornek: 09:00
        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; }
    }
}
