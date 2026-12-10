using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: /api/veterinerler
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
