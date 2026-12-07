using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Areas.Admin.Controllers
{
    // Veteriner CRUD + veterinerin verebildigi hizmetler (VeterinerHizmet ara tablosu)
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerController(AppDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // GET: /Admin/Veteriner
        public async Task<IActionResult> Index()
        {
            var veterinerler = await _db.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
                .OrderBy(v => v.Ad)
                .ToListAsync();
            return View(veterinerler);
        }

        // GET: /Admin/Veteriner/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var veteriner = await _db.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }
            return View(veteriner);
        }

        // GET: /Admin/Veteriner/Ekle
        public async Task<IActionResult> Ekle()
        {
            var model = new VeterinerFormViewModel();
            model.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View(model);
        }

        // POST: /Admin/Veteriner/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
        {
            // Eklerken giris hesabi da olusturulacagi icin e-posta ve sifre zorunlu.
            if (string.IsNullOrWhiteSpace(model.Eposta))
            {
                ModelState.AddModelError("Eposta", "Giriş e-postası zorunludur.");
            }
            if (string.IsNullOrWhiteSpace(model.Sifre))
            {
                ModelState.AddModelError("Sifre", "Giriş şifresi zorunludur.");
            }

            if (!ModelState.IsValid)
            {
                model.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            // 1) Veterinerin giris yapacagi Identity hesabini olustur ve "Veteriner" rolune ekle.
            var kullanici = new Kullanici
            {
                UserName = model.Eposta,
                Email = model.Eposta,
                EmailConfirmed = true,
                Ad = model.Ad,
                Soyad = model.Soyad
            };
            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre!);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }
                model.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Veteriner");

            // 2) Veteriner kaydini olustur ve hesaba bagla.
            var veteriner = new Veteriner
            {
                Ad = model.Ad,
                Soyad = model.Soyad,
                UzmanlikAlani = model.UzmanlikAlani,
                KullaniciId = kullanici.Id
            };

            // 3) Isaretlenen hizmetleri ara tabloya ekle.
            foreach (var hizmetId in model.SeciliHizmetIdleri)
            {
                veteriner.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hizmetId });
            }

            _db.Veterinerler.Add(veteriner);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Veteriner eklendi. Müsaitlik saatlerini eklemeyi unutmayın.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Veteriner/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var veteriner = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            var model = new VeterinerFormViewModel
            {
                Id = veteriner.Id,
                Ad = veteriner.Ad,
                Soyad = veteriner.Soyad,
                UzmanlikAlani = veteriner.UzmanlikAlani,
                SeciliHizmetIdleri = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList(),
                TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync()
            };
            return View(model);
        }

        // POST: /Admin/Veteriner/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                model.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            var veteriner = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            veteriner.Ad = model.Ad;
            veteriner.Soyad = model.Soyad;
            veteriner.UzmanlikAlani = model.UzmanlikAlani;

            // Hizmetleri guncellemenin en basit yolu: eskileri sil, isaretlenenleri yeniden ekle.
            veteriner.VeterinerHizmetler.Clear();
            foreach (var hizmetId in model.SeciliHizmetIdleri)
            {
                veteriner.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hizmetId });
            }

            await _db.SaveChangesAsync();

            TempData["Basari"] = "Veteriner güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Veteriner/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var veteriner = await _db.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }
            return View(veteriner);
        }

        // POST: /Admin/Veteriner/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var veteriner = await _db.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }

            // Randevusu olan veteriner silinirse randevu gecmisi bozulur; izin vermiyoruz.
            bool randevusuVar = await _db.Randevular.AnyAsync(r => r.VeterinerId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = "Bu veterinere ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            // Veterinerin giris hesabini siliyoruz. Veteriner kaydi hesaba "Cascade" ile bagli oldugu icin
            // veteriner, musaitlikleri ve hizmet baglantilari da otomatik silinir.
            var kullanici = await _kullaniciYoneticisi.FindByIdAsync(veteriner.KullaniciId);
            if (kullanici != null)
            {
                await _kullaniciYoneticisi.DeleteAsync(kullanici);
            }
            else
            {
                _db.Veterinerler.Remove(veteriner);
                await _db.SaveChangesAsync();
            }

            TempData["Basari"] = "Veteriner silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
