using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: /api/veterinerler   (herkese acik bilgiler, giris gerekmez)
    // [ApiController]: model dogrulamasi otomatik yapilir, hatali istekte 400 doner.
    [ApiController]
    [Route("api/[controller]")]
    public class VeterinerlerController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly RandevuServisi _randevuServisi;

        public VeterinerlerController(AppDbContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        // GET /api/veterinerler               -> tum veterinerler
        // GET /api/veterinerler?uzmanlik=Cerrahi -> uzmanlik alaninda "Cerrahi" gecenler
        [HttpGet]
        public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik)
        {
            var sorgu = _db.Veterinerler.AsQueryable();

            // LINQ ile filtreleme: parametre verildiyse Where eklenir (SQL'de WHERE olur)
            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                sorgu = sorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik));
            }

            // Entity -> DTO donusumunu elle Select ile yapiyoruz (AutoMapper yok)
            var liste = await sorgu
                .OrderBy(v => v.Ad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.Ad + " " + v.Soyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Hizmetler = v.VeterinerHizmetler.Select(vh => vh.Hizmet!.Ad).ToList()
                })
                .ToListAsync();

            return Ok(liste);   // 200
        }

        // GET /api/veterinerler/2
        [HttpGet("{id}")]
        public async Task<ActionResult<VeterinerDto>> Getir(int id)
        {
            var veteriner = await _db.Veterinerler
                .Where(v => v.Id == id)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.Ad + " " + v.Soyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Hizmetler = v.VeterinerHizmetler.Select(vh => vh.Hizmet!.Ad).ToList()
                })
                .FirstOrDefaultAsync();

            if (veteriner == null)
            {
                return NotFound(new { mesaj = "Veteriner bulunamadı." });   // 404
            }
            return Ok(veteriner);
        }

        // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-01
        // O tarihte bu hizmet icin uygun veterinerler ve bos saatleri.
        // Randevu Al sayfasindaki jQuery bu uca istek atar.
        [HttpGet("uygun")]
        public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun(int hizmetId, DateOnly tarih, int? veterinerId)
        {
            if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            {
                return NotFound(new { mesaj = "Hizmet bulunamadı." });
            }

            // Hesaplama is kurali oldugu icin RandevuServisi'nde; burada sadece DTO'ya ceviriyoruz.
            var uygunlar = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);

            var sonuc = uygunlar.Select(u => new UygunVeterinerDto
            {
                VeterinerId = u.VeterinerId,
                AdSoyad = u.AdSoyad,
                UzmanlikAlani = u.UzmanlikAlani,
                Saatler = u.Saatler.Select(s => s.ToString("HH:mm")).ToList()
            }).ToList();

            return Ok(sonuc);
        }
    }
}
