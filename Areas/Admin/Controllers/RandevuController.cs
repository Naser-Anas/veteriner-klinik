using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers
{
    // Admin: tum randevulari gorur, onaylar, reddeder ve gerekirse siler.
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class RandevuController : Controller
    {
        private readonly AppDbContext _db;
        private readonly RandevuServisi _randevuServisi;

        public RandevuController(AppDbContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        // GET: /Admin/Randevu?durum=Bekliyor   (durum verilirse filtrelenir)
        public async Task<IActionResult> Index(RandevuDurumu? durum)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (durum != null)
            {
                sorgu = sorgu.Where(r => r.Durum == durum);
            }

            var randevular = await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();
            ViewBag.SeciliDurum = durum;
            return View(randevular);
        }

        // GET: /Admin/Randevu/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var randevu = await RandevuGetirAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }
            return View(randevu);
        }

        // POST: /Admin/Randevu/Onayla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var sonuc = await _randevuServisi.OnaylaAsync(id);
            MesajYaz(sonuc);
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Randevu/Reddet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            var sonuc = await _randevuServisi.ReddetAsync(id);
            MesajYaz(sonuc);
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Randevu/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await RandevuGetirAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }
            return View(randevu);
        }

        // POST: /Admin/Randevu/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }

            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Randevu silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<Randevu?> RandevuGetirAsync(int id)
        {
            return await _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        private void MesajYaz(RandevuSonucu sonuc)
        {
            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
            }
            else
            {
                TempData["Hata"] = sonuc.Mesaj;
            }
        }
    }
}
