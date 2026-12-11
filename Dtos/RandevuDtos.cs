using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Dtos
{
    // POST /api/randevular istek govdesi (JSON)
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hayvan Id'si giriniz.")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet Id'si giriniz.")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner Id'si giriniz.")]
        public int VeterinerId { get; set; }

        // Ornek: "2026-12-14T10:30:00"
        [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
        public DateTime? BaslangicZamani { get; set; }
    }

    // Randevu cevabi (entity yerine sadece gereken alanlar)
    public class RandevuDto
    {
        public int Id { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public string VeterinerAdi { get; set; } = string.Empty;
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
    }
}
