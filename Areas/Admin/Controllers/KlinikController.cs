using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers
{
    // Projede tek bir klinik var (odevde tek klinik kabul ediliyor).
    // Bu yuzden sadece goruntuleme ve duzenleme yeterli.
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class KlinikController : Controller
    {
        private readonly AppDbContext _db;

        public KlinikController(AppDbContext db)
        {
            _db = db;
        }

        // GET: /Admin/Klinik
        public async Task<IActionResult> Index()
        {
            var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
            if (klinik == null)
            {
                return NotFound();
            }
            return View(klinik);
        }

        // GET: /Admin/Klinik/Duzenle/1
        public async Task<IActionResult> Duzenle(int id)
        {
            var klinik = await _db.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }
            return View(klinik);
        }

        // POST: /Admin/Klinik/Duzenle/1
        // [Bind]: sadece listelenen alanlar formdan alinir (fazladan alan gonderilmesini engeller).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            if (id != klinik.Id)
            {
                return NotFound();
            }

            // Data Annotation ile yazilamayan kural: kapanis saati acilistan sonra olmali.
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                return View(klinik);
            }

            _db.Update(klinik);
            await _db.SaveChangesAsync();

            TempData["Basari"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
