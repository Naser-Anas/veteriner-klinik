using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: /api/hayvanlar
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(AuthenticationSchemes = ApiKimlik.Semalar)]   // cookie veya bearer token; giris yoksa 401
    public class HayvanlarController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly AsiServisi _asiServisi;

        public HayvanlarController(AppDbContext db, AsiServisi asiServisi)
        {
            _db = db;
            _asiServisi = asiServisi;
        }

        // GET /api/hayvanlar/5/asilar
        // Hayvanin gecmis ve yaklasan asilari. Sadece hayvanin sahibi, muayene eden veteriner veya admin erisir.
        [HttpGet("{id}/asilar")]
        public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
        {
            if (!await _db.EvcilHayvanlar.AnyAsync(h => h.Id == id))
            {
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });   // 404
            }

            // Yetki kurali AsiServisi'nde (MVC ve MCP de ayni kurali kullanir)
            if (!await _asiServisi.HayvanaErisebilirMiAsync(id, User))
            {
                return Forbid();   // 403: giris yapilmis ama bu hayvana yetki yok
            }

            var takvim = await _asiServisi.AsiTakviminiGetirAsync(id);

            var dto = new AsiTakvimiDto
            {
                HayvanId = takvim!.Hayvan.Id,
                HayvanAdi = takvim.Hayvan.Ad,
                GecmisAsilar = takvim.GecmisAsilar.Select(a => new AsiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi
                }).ToList(),
                YaklasanAsilar = takvim.YaklasanAsilar.Select(a => new AsiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiDozTarihi = a.SonrakiDozTarihi
                }).ToList()
            };

            return Ok(dto);
        }
    }
}
