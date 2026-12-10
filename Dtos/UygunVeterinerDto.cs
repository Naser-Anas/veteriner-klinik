namespace VeterinerKlinik.Dtos
{
    // API'nin "uygun veteriner ve saatler" cevabi.
    // Entity yerine DTO donuyoruz: sadece gereken alanlar disari cikar,
    // iliskili tablolar yuzunden sonsuz JSON dongusu olusmaz.
    public class UygunVeterinerDto
    {
        public int VeterinerId { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> Saatler { get; set; } = new();   // "HH:mm" biciminde
    }
}
