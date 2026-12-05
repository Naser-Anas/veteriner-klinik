using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Randevunun hangi asamada oldugu. Veritabaninda sayi olarak (0, 1, 2, 3) saklanir.
    // Gecisler: Bekliyor -> Onaylandi -> Tamamlandi
    //           Bekliyor -> Reddedildi
    public enum RandevuDurumu
    {
        Bekliyor = 0,

        [Display(Name = "Onaylandı")]
        Onaylandi = 1,

        Reddedildi = 2,

        [Display(Name = "Tamamlandı")]
        Tamamlandi = 3
    }
}
