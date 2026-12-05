namespace VeterinerKlinik.Models
{
    // Coka-cok ara tablo: "Hangi veteriner hangi hizmeti verebilir?"
    // Bir veteriner birden fazla hizmet verir, bir hizmeti birden fazla veteriner verir.
    // Birincil anahtar (VeterinerId + HizmetId) AppDbContext icinde tanimlanir.
    public class VeterinerHizmet
    {
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
    }
}
