using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels
{
    // Ana sayfada uc farkli veri gosteriyoruz; hepsini tek bir modelde topladik.
    public class AnaSayfaViewModel
    {
        public Klinik? Klinik { get; set; }
        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<Veteriner> Veterinerler { get; set; } = new();
    }
}
