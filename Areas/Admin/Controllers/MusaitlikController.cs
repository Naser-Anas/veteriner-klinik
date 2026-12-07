using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers
{
    // Veterinerlerin haftalik calisma saatleri (Musaitlik) CRUD
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class MusaitlikController : Controller
    {
        private readonly AppDbContext _db;

        public MusaitlikController(AppDbContext db)
        {
            _db = db;
        }

        // GET: /Admin/Musaitlik?veterinerId=2  (veterinerId verilirse sadece o veterineri listeler)
        public async Task<IActionResult> Index(int? veterinerId)
        {
            var sorgu = _db.Musaitlikler.Include(m => m.Veteriner).AsQueryable();

            if (veterinerId != null)
            {
                sorgu = sorgu.Where(m => m.VeterinerId == veterinerId);
            }

            var liste = await sorgu.ToListAsync();

            // Siralama: once veteriner adi, sonra gun (Pazartesi ilk), sonra saat
            liste = liste
                .OrderBy(m => m.Veteriner!.Ad)
                .ThenBy(m => m.Gun == DayOfWeek.Sunday ? 7 : (int)m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .ToList();

            ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.OrderBy(v => v.Ad).ToListAsync(), "Id", "AdSoyad", veterinerId);
            ViewBag.SeciliVeterinerId = veterinerId;
            return View(liste);
        }

        // GET: /Admin/Musaitlik/Ekle?veterinerId=2
        public async Task<IActionResult> Ekle(int? veterinerId)
        {
            var musaitlik = new Musaitlik
            {
                VeterinerId = veterinerId ?? 0,
                BaslangicSaati = new TimeOnly(9, 0),
                BitisSaati = new TimeOnly(17, 0)
            };
            await ListeleriHazirlaAsync();
            return View(musaitlik);
        }

        // POST: /Admin/Musaitlik/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] Musaitlik musaitlik)
        {
            await KontrolEtAsync(musaitlik);

            if (!ModelState.IsValid)
            {
                await ListeleriHazirlaAsync();
                return View(musaitlik);
            }

            _db.Musaitlikler.Add(musaitlik);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Müsaitlik eklendi.";
            return RedirectToAction(nameof(Index), new { veterinerId = musaitlik.VeterinerId });
        }

        // GET: /Admin/Musaitlik/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var musaitlik = await _db.Musaitlikler.FindAsync(id);
            if (musaitlik == null)
            {
                return NotFound();
            }
            await ListeleriHazirlaAsync();
            return View(musaitlik);
        }

        // POST: /Admin/Musaitlik/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] Musaitlik musaitlik)
        {
            if (id != musaitlik.Id)
            {
                return NotFound();
            }

            await KontrolEtAsync(musaitlik);

            if (!ModelState.IsValid)
            {
                await ListeleriHazirlaAsync();
                return View(musaitlik);
            }

            _db.Update(musaitlik);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Müsaitlik güncellendi.";
            return RedirectToAction(nameof(Index), new { veterinerId = musaitlik.VeterinerId });
        }

        // GET: /Admin/Musaitlik/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var musaitlik = await _db.Musaitlikler.Include(m => m.Veteriner).FirstOrDefaultAsync(m => m.Id == id);
            if (musaitlik == null)
            {
                return NotFound();
            }
            return View(musaitlik);
        }

        // POST: /Admin/Musaitlik/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var musaitlik = await _db.Musaitlikler.FindAsync(id);
            if (musaitlik == null)
            {
                return NotFound();
            }

            _db.Musaitlikler.Remove(musaitlik);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Müsaitlik silindi.";
            return RedirectToAction(nameof(Index), new { veterinerId = musaitlik.VeterinerId });
        }

        // Data Annotation ile yazilamayan kurallar
        private async Task KontrolEtAsync(Musaitlik musaitlik)
        {
            if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
            {
                ModelState.AddModelError("BitisSaati", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            if (!await _db.Veterinerler.AnyAsync(v => v.Id == musaitlik.VeterinerId))
            {
                ModelState.AddModelError("VeterinerId", "Lütfen bir veteriner seçiniz.");
            }

            // Ayni veterinerin ayni gun icin cakisan baska bir musaitlik araligi olmasin.
            // Iki aralik cakisir: yeniBaslangic < eskiBitis VE yeniBitis > eskiBaslangic
            bool cakisiyor = await _db.Musaitlikler.AnyAsync(m =>
                m.Id != musaitlik.Id &&
                m.VeterinerId == musaitlik.VeterinerId &&
                m.Gun == musaitlik.Gun &&
                musaitlik.BaslangicSaati < m.BitisSaati &&
                musaitlik.BitisSaati > m.BaslangicSaati);

            if (cakisiyor)
            {
                ModelState.AddModelError(string.Empty, "Bu veterinerin o gün için çakışan bir müsaitlik aralığı zaten var.");
            }
        }

        // Formdaki acilir listeler (veteriner ve gun)
        private async Task ListeleriHazirlaAsync()
        {
            ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.OrderBy(v => v.Ad).ToListAsync(), "Id", "AdSoyad");

            var gunler = GunYardimcisi.HaftaninGunleri()
                .Select(g => new SelectListItem { Value = g.ToString(), Text = GunYardimcisi.TurkceAd(g) });
            ViewBag.Gunler = gunler;
        }
    }
}
