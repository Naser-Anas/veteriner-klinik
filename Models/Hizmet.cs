using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Klinigin sundugu hizmetler: Muayene, Asi, Kisirlastirma vb.
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        // Randevu bitis saati bu sureye gore hesaplanir (cakisma kontrolu icin onemli).
        [Required(ErrorMessage = "{0} zorunludur.")]
        [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dk)")]
        public int SureDakika { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Range(0, 100000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        // Bu hizmeti verebilen veterinerler (coka-cok ara tablo uzerinden)
        public List<VeterinerHizmet> VeterinerHizmetler { get; set; } = new();

        public List<Randevu> Randevular { get; set; } = new();
    }
}
