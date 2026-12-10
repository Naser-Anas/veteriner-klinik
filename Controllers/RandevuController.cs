using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers
{
    // Uyenin randevulari: Randevu Al, Randevularim, Detay, Duzenle (tarih/saat), Sil (iptal)
    [Authorize(Roles = "Uye")]
    public class RandevuController : Controller
    {
        private readonly AppDbContext _db;
        private readonly RandevuServisi _randevuServisi;

        public RandevuController(AppDbContext db, RandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        // YETKI KONTROLU (IDOR): randevu sadece hayvanin sahibi giris yapan kullanici ise bulunur.
        private async Task<Randevu?> KendiRandevusunuGetirAsync(int id)
        {
            return await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == KullaniciId());
        }

        // GET: /Randevu  (Randevularim)
        public async Task<IActionResult> Index()
        {
            var randevular = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .Where(r => r.EvcilHayvan!.SahipId == KullaniciId())
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
            return View(randevular);
        }

        // GET: /Randevu/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var randevu = await KendiRandevusunuGetirAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }
            return View(randevu);
        }

        // GET: /Randevu/Olustur  (Randevu Al)
        public async Task<IActionResult> Olustur()
        {
            await ListeleriHazirlaAsync();
            return View(new RandevuAlViewModel());
        }

        // POST: /Randevu/Olustur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(RandevuAlViewModel model)
        {
            int veterinerId = 0;
            TimeOnly saat = default;

            // Secilen deger "veterinerId|saat" bicimindedir (ornek "2|10:15"); parcalara ayiriyoruz.
            if (model.SecilenSaat != null)
            {
                var parcalar = model.SecilenSaat.Split('|');
                if (parcalar.Length != 2 || !int.TryParse(parcalar[0], out veterinerId) || !TimeOnly.TryParse(parcalar[1], out saat))
                {
                    ModelState.AddModelError("SecilenSaat", "Geçersiz saat seçimi.");
                }
            }

            if (!ModelState.IsValid)
            {
                await ListeleriHazirlaAsync();
                return View(model);
            }

            DateTime baslangic = model.Tarih!.Value.ToDateTime(saat);

            // ONEMLI: Istemcideki liste sadece kolaylik icindir. Asil kontrol burada,
            // sunucu tarafinda RandevuServisi ile yapilir (cakisma, musaitlik, sahiplik...).
            var sonuc = await _randevuServisi.RandevuOlusturAsync(KullaniciId(), model.EvcilHayvanId!.Value, model.HizmetId!.Value, veterinerId, baslangic);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                await ListeleriHazirlaAsync();
                return View(model);
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // GET: /Randevu/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var randevu = await KendiRandevusunuGetirAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }

            var model = new RandevuDuzenleViewModel
            {
                Id = randevu.Id,
                Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
                Saat = TimeOnly.FromDateTime(randevu.BaslangicZamani),
                Randevu = randevu
            };
            return View(model);
        }

        // POST: /Randevu/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, RandevuDuzenleViewModel model)
        {
            var randevu = await KendiRandevusunuGetirAsync(id);
            if (randevu == null || id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Sahiplik ve tum randevu kurallari serviste tekrar kontrol edilir.
                var sonuc = await _randevuServisi.RandevuGuncelleAsync(id, KullaniciId(), model.Tarih.ToDateTime(model.Saat));
                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Detay), new { id });
                }
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            }

            model.Randevu = randevu;
            return View(model);
        }

        // GET: /Randevu/Sil/5  (iptal onay sayfasi)
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await KendiRandevusunuGetirAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }
            return View(randevu);
        }

        // POST: /Randevu/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var sonuc = await _randevuServisi.IptalEtAsync(id, KullaniciId());
            if (!sonuc.Basarili)
            {
                // Randevu baskasina aitse servis "bulunamadi" der; bilgi sizdirmamak icin 404 donuyoruz.
                if (sonuc.Mesaj == "Randevu bulunamadı.")
                {
                    return NotFound();
                }
                TempData["Hata"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // Randevu Al formundaki acilir listeler: sadece kullanicinin kendi hayvanlari ve tum hizmetler
        private async Task ListeleriHazirlaAsync()
        {
            var hayvanlar = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == KullaniciId())
                .OrderBy(h => h.Ad)
                .ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");

            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hizmetler = hizmetler
                .Select(h => new SelectListItem { Value = h.Id.ToString(), Text = h.Ad + " (" + h.SureDakika + " dk, " + h.Ucret.ToString("0.00") + " TL)" })
                .ToList();
        }
    }
}
