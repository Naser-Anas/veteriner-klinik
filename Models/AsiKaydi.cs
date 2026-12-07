using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Yapıldığı Tarih")]
        public DateOnly YapildigiTarih { get; set; }

        // Soru isareti (?) = bos birakilabilir. Her asinin tekrar dozu olmayabilir.
        [Display(Name = "Sonraki Doz Tarihi")]
        public DateOnly? SonrakiDozTarihi { get; set; }
    }
}
