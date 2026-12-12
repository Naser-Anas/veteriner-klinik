using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: /api/randevular  (sadece Uye kendi hayvanlari icin)
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Uye", AuthenticationSchemes = ApiKimlik.Semalar)]
    public class RandevularController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly RandevuServisi _randevuServisi;

        public RandevularController(AppDbContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        // Kullanicinin kendi randevusunu DTO olarak getirir; baskasinin randevusu ise null doner.
        private async Task<RandevuDto?> KendiRandevuDtosunuGetirAsync(int id)
        {
            return await _db.Randevular
                .Where(r => r.Id == id && r.EvcilHayvan!.SahipId == KullaniciId())
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    HayvanAdi = r.EvcilHayvan!.Ad,
                    HizmetAdi = r.Hizmet!.Ad,
                    VeterinerAdi = r.Veteriner!.Ad + " " + r.Veteriner.Soyad,
                    BaslangicZamani = r.BaslangicZamani,
                    BitisZamani = r.BitisZamani,
                    Ucret = r.Ucret,
                    Durum = r.Durum.ToString()
                })
                .FirstOrDefaultAsync();
        }

        // GET /api/randevular/5   (sadece kendi randevusu)
        [HttpGet("{id}")]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            var randevu = await KendiRandevuDtosunuGetirAsync(id);
            if (randevu == null)
            {
                return NotFound(new { mesaj = "Randevu bulunamadı." });   // 404
            }
            return Ok(randevu);   // 200
        }

        // POST /api/randevular
        // Govde: { "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangicZamani": "2026-12-14T10:30:00" }
        [HttpPost]
        public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
        {
            // [ApiController] sayesinde DTO'daki Data Annotation hatalari otomatik 400 doner.

            // Tum kurallar (sahiplik, cakisma, musaitlik...) RandevuServisi'nde kontrol edilir.
            var sonuc = await _randevuServisi.RandevuOlusturAsync(KullaniciId(), dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.BaslangicZamani!.Value);

            if (!sonuc.Basarili)
            {
                return BadRequest(new { mesaj = sonuc.Mesaj });   // 400 + nedeni
            }

            var randevu = await KendiRandevuDtosunuGetirAsync(sonuc.Randevu!.Id);

            // 201 Created: cevapta yeni kaydin adresi (Location basligi) ve kendisi doner.
            return CreatedAtAction(nameof(Getir), new { id = randevu!.Id }, randevu);
        }
    }
}
