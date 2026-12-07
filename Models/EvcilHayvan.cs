using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VeterinerKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        // Ornek: Kedi, Kopek, Kus
        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Irk")]
        public string Irk { get; set; } = string.Empty;

        // DateOnly: sadece tarih (saat yok)
        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Range(0.1, 200, ErrorMessage = "{0} {1} ile {2} kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double Kilo { get; set; }

        // Fotograf opsiyonel; dosya wwwroot/uploads altina kaydedilir, burada sadece yolu tutulur.
        [StringLength(200)]
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        // Hayvanin sahibi olan kullanicinin Id'si.
        // Formdan alinmaz, giris yapan kullanicidan sunucuda doldurulur (guvenlik icin).
        [ValidateNever]
        public string SahipId { get; set; } = string.Empty;

        [ValidateNever]
        public Kullanici? Sahip { get; set; }

        public List<AsiKaydi> AsiKayitlari { get; set; } = new();
        public List<Randevu> Randevular { get; set; } = new();
    }
}
