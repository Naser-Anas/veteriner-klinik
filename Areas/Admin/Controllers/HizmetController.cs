using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers
{
    // Hizmet CRUD islemleri (Listele, Detay, Ekle, Duzenle, Sil)
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly AppDbContext _db;

        public HizmetController(AppDbContext db)
        {
            _db = db;
        }

        // GET: /Admin/Hizmet
        public async Task<IActionResult> Index()
        {
            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View(hizmetler);
        }

        // GET: /Admin/Hizmet/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            // Include: hizmeti verebilen veterinerleri de birlikte getir
            var hizmet = await _db.Hizmetler
                .Include(h => h.VeterinerHizmetler)
                .ThenInclude(vh => vh.Veteriner)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        // GET: /Admin/Hizmet/Ekle
        public IActionResult Ekle()
        {
            return View();
        }

        // POST: /Admin/Hizmet/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("Ad,SureDakika,Ucret,Aciklama")] Hizmet hizmet)
        {
            if (!ModelState.IsValid)
            {
                return View(hizmet);
            }

            _db.Hizmetler.Add(hizmet);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Hizmet eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Hizmet/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        // POST: /Admin/Hizmet/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,SureDakika,Ucret,Aciklama")] Hizmet hizmet)
        {
            if (id != hizmet.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(hizmet);
            }

            // Not: Ucret degisse bile eski randevularin ucreti degismez,
            // cunku randevu olusturulurken ucret randevuya kopyalanir.
            _db.Update(hizmet);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Hizmet güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Hizmet/Sil/5  (silme onay sayfasi)
        public async Task<IActionResult> Sil(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }
            return View(hizmet);
        }

        // POST: /Admin/Hizmet/Sil/5
        // ActionName("Sil"): GET ve POST metotlarinin parametreleri ayni oldugu icin
        // POST metoduna farkli bir C# adi verip adresini "Sil" yapiyoruz.
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            // Bu hizmete ait randevu varsa silme (veritabaninda da Restrict ayarli).
            bool randevusuVar = await _db.Randevular.AnyAsync(r => r.HizmetId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
