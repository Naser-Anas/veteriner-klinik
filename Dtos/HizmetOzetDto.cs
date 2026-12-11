namespace VeterinerKlinik.Dtos
{
    // Rapor satiri: bir hizmet turu icin randevu sayisi ve toplam ciro
    public class HizmetOzetDto
    {
        public string HizmetAdi { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
        public decimal Ciro { get; set; }
    }
}
