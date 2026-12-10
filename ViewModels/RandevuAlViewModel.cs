using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels
{
    // "Randevu Al" formu: Hayvan -> Hizmet -> Tarih secilir, sonra uygun veteriner+saat secilir.
    public class RandevuAlViewModel
    {
        [Required(ErrorMessage = "Lütfen bir hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Lütfen bir hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Lütfen bir tarih seçiniz.")]
        [Display(Name = "Tarih")]
        public DateOnly? Tarih { get; set; }

        // jQuery ile doldurulan listeden secilen deger. Bicim: "veterinerId|saat"  (ornek: "2|10:15")
        [Required(ErrorMessage = "Lütfen uygun bir veteriner ve saat seçiniz.")]
        [Display(Name = "Veteriner ve Saat")]
        public string? SecilenSaat { get; set; }
    }
}
