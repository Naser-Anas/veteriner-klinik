namespace VeterinerKlinik.Dtos
{
    // GET /api/veterinerler cevabindaki her bir veteriner
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new();
    }
}
