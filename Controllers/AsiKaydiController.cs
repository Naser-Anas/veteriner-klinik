using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    // Asi kaydi CRUD. Uye kendi hayvanlarina, veteriner muayene ettigi hayvanlara asi ekleyebilir.
    // Erisim kurali AsiServisi.HayvanaErisebilirMiAsync icinde tek yerde yazilidir.
    [Authorize(Roles = "Uye,Veteriner")]
    public class AsiKaydiController : Controller
    {
        private readonly AppDbContext _db;
        private readonly AsiServisi _asiServisi;

        public AsiKaydiController(AppDbContext db, AsiServisi asiServisi)
        {
            _db = db;
            _asiServisi = asiServisi;
        }

        // GET: /AsiKaydi?hayvanId=5  (hayvanin asi takvimi)
        public async Task<IActionResult> Index(int hayvanId)
        {
            if (!await _asiServisi.HayvanaErisebilirMiAsync(hayvanId, User))
            {
                return NotFound();
            }

            var takvim = await _asiServisi.AsiTakviminiGetirAsync(hayvanId);
            if (takvim == null)
            {
                return NotFound();
            }
            return View(takvim);
        }

        // GET: /AsiKaydi/Ekle?hayvanId=5
        public async Task<IActionResult> Ekle(int hayvanId)
        {
            if (!await _asiServisi.HayvanaErisebilirMiAsync(hayvanId, User))
            {
                return NotFound();
            }

            var asi = new AsiKaydi
            {
                EvcilHayvanId = hayvanId,
                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
            };
            ViewBag.HayvanAdi = await HayvanAdiAsync(hayvanId);
            return View(asi);
        }

        // POST: /AsiKaydi/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
        {
            // Formdaki gizli EvcilHayvanId degistirilmis olabilir; tekrar kontrol ediyoruz.
            if (!await _asiServisi.HayvanaErisebilirMiAsync(asi.EvcilHayvanId, User))
            {
                return NotFound();
            }

            TarihleriKontrolEt(asi);

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = await HayvanAdiAsync(asi.EvcilHayvanId);
                return View(asi);
            }

            _db.AsiKayitlari.Add(asi);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı eklendi.";
            return GeriDon(asi.EvcilHayvanId);
        }

        // GET: /AsiKaydi/Duzenle/3
        public async Task<IActionResult> Duzenle(int id)
        {
            var asi = await ErisilebilirAsiyiGetirAsync(id);
            if (asi == null)
            {
                return NotFound();
            }

            ViewBag.HayvanAdi = await HayvanAdiAsync(asi.EvcilHayvanId);
            return View(asi);
        }

        // POST: /AsiKaydi/Duzenle/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
        {
            var asi = await ErisilebilirAsiyiGetirAsync(id);
            if (asi == null || id != form.Id)
            {
                return NotFound();
            }

            form.EvcilHayvanId = asi.EvcilHayvanId;   // hayvan degistirilemez
            TarihleriKontrolEt(form);

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = await HayvanAdiAsync(asi.EvcilHayvanId);
                return View(form);
            }

            asi.AsiAdi = form.AsiAdi;
            asi.YapildigiTarih = form.YapildigiTarih;
            asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return GeriDon(asi.EvcilHayvanId);
        }

        // GET: /AsiKaydi/Sil/3
        public async Task<IActionResult> Sil(int id)
        {
            var asi = await ErisilebilirAsiyiGetirAsync(id);
            if (asi == null)
            {
                return NotFound();
            }

            ViewBag.HayvanAdi = await HayvanAdiAsync(asi.EvcilHayvanId);
            return View(asi);
        }

        // POST: /AsiKaydi/Sil/3
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var asi = await ErisilebilirAsiyiGetirAsync(id);
            if (asi == null)
            {
                return NotFound();
            }

            _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı silindi.";
            return GeriDon(asi.EvcilHayvanId);
        }

        // ---------------- Yardimci metotlar ----------------

        // Asi kaydini getirir; kullanicinin bu kaydin hayvanina erisimi yoksa null doner.
        private async Task<AsiKaydi?> ErisilebilirAsiyiGetirAsync(int asiId)
        {
            var asi = await _db.AsiKayitlari.FindAsync(asiId);
            if (asi == null)
            {
                return null;
            }

            if (!await _asiServisi.HayvanaErisebilirMiAsync(asi.EvcilHayvanId, User))
            {
                return null;
            }
            return asi;
        }

        private void TarihleriKontrolEt(AsiKaydi asi)
        {
            if (asi.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("YapildigiTarih", "Yapıldığı tarih bugünden sonra olamaz.");
            }
            if (asi.SonrakiDozTarihi != null && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            {
                ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
            }
        }

        private async Task<string> HayvanAdiAsync(int hayvanId)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(hayvanId);
            return hayvan?.Ad ?? "";
        }

        // Islemden sonra: uye hayvan detayina, veteriner asi takvimi sayfasina doner.
        private IActionResult GeriDon(int hayvanId)
        {
            if (User.IsInRole("Uye"))
            {
                return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
            }
            return RedirectToAction(nameof(Index), new { hayvanId });
        }
    }
}
