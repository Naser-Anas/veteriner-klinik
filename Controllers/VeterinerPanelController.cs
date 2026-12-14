using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers
{
    // Veteriner paneli: veteriner SADECE kendi randevularini gorur, onaylar/reddeder, muayene notu girer.
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly AppDbContext _db;
        private readonly RandevuServisi _randevuServisi;

        public VeterinerPanelController(AppDbContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        // Giris yapan kullaniciya bagli veteriner kaydi
        private async Task<Veteriner?> GirisYapanVeterinerAsync()
        {
            string kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            return await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
        }

        // YETKI KONTROLU: randevu sadece bu veterinere aitse bulunur (baska veterinerin randevusu -> null)
        private async Task<Randevu?> KendiRandevusunuGetirAsync(int id)
        {
            var veteriner = await GirisYapanVeterinerAsync();
            if (veteriner == null)
            {
                return null;
            }

            return await _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);
        }

        // GET: /VeterinerPanel
        public async Task<IActionResult> Index()
        {
            var veteriner = await GirisYapanVeterinerAsync();
            if (veteriner == null)
            {
                return NotFound();
            }

            var randevular = await _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veteriner.Id)   // sadece kendi randevulari
                .OrderBy(r => r.BaslangicZamani)
                .ToListAsync();

            ViewBag.VeterinerAdi = veteriner.AdSoyad;
            return View(randevular);
        }

        // POST: /VeterinerPanel/Onayla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            if (await KendiRandevusunuGetirAsync(id) == null)
            {
                return NotFound();
            }

            var sonuc = await _randevuServisi.OnaylaAsync(id);
            MesajYaz(sonuc);
            return RedirectToAction(nameof(Index));
        }

        // POST: /VeterinerPanel/Reddet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            if (await KendiRandevusunuGetirAsync(id) == null)
            {
                return NotFound();
            }

            var sonuc = await _randevuServisi.ReddetAsync(id);
            MesajYaz(sonuc);
            return RedirectToAction(nameof(Index));
        }

        // GET: /VeterinerPanel/MuayeneNotu/5
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await KendiRandevusunuGetirAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }

            // Not sadece onaylanmis randevuya girilebilir; formu bosuna acmak yerine bastan uyar.
            if (randevu.Durum != RandevuDurumu.Onaylandi)
            {
                TempData["Hata"] = "Muayene notu sadece onaylanmış randevulara girilebilir.";
                return RedirectToAction(nameof(Index));
            }

            var model = new MuayeneNotuViewModel { Id = randevu.Id, MuayeneNotu = randevu.MuayeneNotu ?? "", Randevu = randevu };
            return View(model);
        }

        // POST: /VeterinerPanel/MuayeneNotu/5  -> randevuyu "Tamamlandi" yapar ve notu kaydeder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneNotu(int id, MuayeneNotuViewModel model)
        {
            var randevu = await KendiRandevusunuGetirAsync(id);
            if (randevu == null || id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                model.Randevu = randevu;
                return View(model);
            }

            var sonuc = await _randevuServisi.TamamlaAsync(id, model.MuayeneNotu);
            MesajYaz(sonuc);
            return RedirectToAction(nameof(Index));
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
