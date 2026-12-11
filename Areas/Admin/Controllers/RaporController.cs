using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers
{
    // Basit tablo halinde rapor sayfasi
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class RaporController : Controller
    {
        private readonly RaporServisi _raporServisi;

        public RaporController(RaporServisi raporServisi)
        {
            _raporServisi = raporServisi;
        }

        // GET: /Admin/Rapor?baslangic=2026-12-01&bitis=2026-12-31
        public async Task<IActionResult> Index(DateOnly? baslangic, DateOnly? bitis)
        {
            var rapor = await _raporServisi.HizmetOzetiGetirAsync(baslangic, bitis);

            ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
            ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
            return View(rapor);
        }
    }
}
