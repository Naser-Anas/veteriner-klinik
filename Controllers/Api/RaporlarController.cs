using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api
{
    // REST API: /api/raporlar  (sadece Admin)
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin", AuthenticationSchemes = ApiKimlik.Semalar)]
    public class RaporlarController : ControllerBase
    {
        private readonly RaporServisi _raporServisi;

        public RaporlarController(RaporServisi raporServisi)
        {
            _raporServisi = raporServisi;
        }

        // GET /api/raporlar/hizmet-ozet?baslangic=2026-12-01&bitis=2026-12-31
        // Hizmet turune gore randevu sayisi ve ciro (LINQ GroupBy + Sum, RaporServisi icinde)
        [HttpGet("hizmet-ozet")]
        public async Task<ActionResult<List<HizmetOzetDto>>> HizmetOzet(DateOnly? baslangic, DateOnly? bitis)
        {
            if (baslangic != null && bitis != null && bitis < baslangic)
            {
                return BadRequest(new { mesaj = "Bitiş tarihi başlangıç tarihinden önce olamaz." });   // 400
            }

            var rapor = await _raporServisi.HizmetOzetiGetirAsync(baslangic, bitis);
            return Ok(rapor);
        }
    }
}
