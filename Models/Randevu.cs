using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Başlangıç")]
        public DateTime BaslangicZamani { get; set; }

        // BitisZamani = BaslangicZamani + Hizmet.SureDakika (RandevuServisi hesaplar)
        [Display(Name = "Bitiş")]
        public DateTime BitisZamani { get; set; }

        // Randevu anindaki ucret kopyalanir. Admin hizmet ucretini sonradan degistirse bile
        // eski randevularin ucreti degismez.
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        [Display(Name = "Oluşturma Tarihi")]
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    }
}
