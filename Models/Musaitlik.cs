using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models
{
    // Veterinerin haftanin hangi gunu, hangi saatler arasinda calistigi.
    // Ornek: Pazartesi 09:00 - 17:00
    public class Musaitlik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // DayOfWeek: .NET'in hazir enum'u (Sunday = 0, Monday = 1, ...)
        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; }
    }
}
