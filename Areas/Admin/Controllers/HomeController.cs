using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers
{
    // [Area("Admin")]: bu controller Admin alaninda (/Admin/...) calisir.
    // [Authorize(Roles = "Admin")]: sadece Admin rolundeki kullanicilar girebilir.
    // Diger kullanicilar "Erisim Engellendi" sayfasina yonlendirilir.
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;

        public HomeController(AppDbContext db)
        {
            _db = db;
        }

        // Admin paneli ana sayfasi: kisa ozet sayilar ve menu
        public async Task<IActionResult> Index()
        {
            ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
            ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
            ViewBag.BekleyenRandevuSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
            ViewBag.ToplamRandevuSayisi = await _db.Randevular.CountAsync();
            return View();
        }
    }
}
