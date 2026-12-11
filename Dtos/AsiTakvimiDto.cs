namespace VeterinerKlinik.Dtos
{
    // Tek bir asi kaydi
    public class AsiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateOnly YapildigiTarih { get; set; }
        public DateOnly? SonrakiDozTarihi { get; set; }
    }

    // GET /api/hayvanlar/{id}/asilar cevabi
    public class AsiTakvimiDto
    {
        public int HayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public List<AsiDto> GecmisAsilar { get; set; } = new();
        public List<AsiDto> YaklasanAsilar { get; set; } = new();
    }
}
