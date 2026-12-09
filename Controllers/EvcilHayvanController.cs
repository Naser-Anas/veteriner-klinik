using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers
{
    // Uyenin kendi evcil hayvanlari (CRUD).
    // ONEMLI: Her islemde hayvanin sahibinin giris yapan kullanici oldugu kontrol edilir.
    // Boylece adres cubugunda id degistirilerek (/EvcilHayvan/Detay/5 -> /6) baskasinin hayvani gorulemez.
    [Authorize(Roles = "Uye")]
    public class EvcilHayvanController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _ortam;
        private readonly AsiServisi _asiServisi;

        // Fotograf icin izin verilen dosya uzantilari ve en buyuk boyut (2 MB)
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png" };
        private const long EnBuyukDosyaBoyutu = 2 * 1024 * 1024;

        public EvcilHayvanController(AppDbContext db, IWebHostEnvironment ortam, AsiServisi asiServisi)
        {
            _db = db;
            _ortam = ortam;
            _asiServisi = asiServisi;
        }

        // Giris yapan kullanicinin Id'si (Identity cookie'sindeki NameIdentifier bilgisi)
        private string KullaniciId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        }

        // YETKI KONTROLU (IDOR korumasi):
        // Hayvani hem Id'ye hem de sahibine gore ariyoruz. Hayvan baskasina aitse null doner
        // ve action NotFound() dondurur. Boylece baskasinin hayvaninin var olup olmadigi bile anlasilmaz.
        private async Task<EvcilHayvan?> KendiHayvaniniGetirAsync(int id)
        {
            return await _db.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == KullaniciId());
        }

        // GET: /EvcilHayvan  (Hayvanlarim)
        public async Task<IActionResult> Index()
        {
            var hayvanlar = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == KullaniciId())   // sadece kendi hayvanlari
                .OrderBy(h => h.Ad)
                .ToListAsync();
            return View(hayvanlar);
        }

        // GET: /EvcilHayvan/Detay/5
        public async Task<IActionResult> Detay(int id)
        {
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }

            // Asi gecmisi ve yaklasan asilar AsiServisi'nden gelir (is kurali tek yerde).
            ViewBag.AsiTakvimi = await _asiServisi.AsiTakviminiGetirAsync(id);
            return View(hayvan);
        }

        // GET: /EvcilHayvan/Ekle
        public IActionResult Ekle()
        {
            return View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today) });
        }

        // POST: /EvcilHayvan/Ekle
        // [Bind]: SahipId ve FotografYolu formdan ALINMAZ; kullanici baskasi adina hayvan ekleyemez.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
        {
            DogumTarihiniKontrolEt(hayvan);
            FotografiKontrolEt(fotograf);

            if (!ModelState.IsValid)
            {
                return View(hayvan);
            }

            hayvan.SahipId = KullaniciId();   // sahip her zaman giris yapan kullanici
            hayvan.FotografYolu = await FotografiKaydetAsync(fotograf);

            _db.EvcilHayvanlar.Add(hayvan);
            await _db.SaveChangesAsync();

            TempData["Basari"] = hayvan.Ad + " eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /EvcilHayvan/Duzenle/5
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }
            return View(hayvan);
        }

        // POST: /EvcilHayvan/Duzenle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form, IFormFile? fotograf)
        {
            // POST'ta da sahiplik kontrolu: formdaki Id degistirilerek baskasinin hayvani guncellenemez.
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null || id != form.Id)
            {
                return NotFound();
            }

            DogumTarihiniKontrolEt(form);
            FotografiKontrolEt(fotograf);

            if (!ModelState.IsValid)
            {
                form.FotografYolu = hayvan.FotografYolu;
                return View(form);
            }

            // Veritabanindaki kaydin sadece izin verilen alanlarini guncelliyoruz.
            hayvan.Ad = form.Ad;
            hayvan.Tur = form.Tur;
            hayvan.Irk = form.Irk;
            hayvan.DogumTarihi = form.DogumTarihi;
            hayvan.Kilo = form.Kilo;

            // Yeni fotograf yuklendiyse eskisini sil, yenisini kaydet.
            if (fotograf != null && fotograf.Length > 0)
            {
                FotografiSil(hayvan.FotografYolu);
                hayvan.FotografYolu = await FotografiKaydetAsync(fotograf);
            }

            await _db.SaveChangesAsync();

            TempData["Basari"] = hayvan.Ad + " güncellendi.";
            return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
        }

        // GET: /EvcilHayvan/Sil/5
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }
            return View(hayvan);
        }

        // POST: /EvcilHayvan/Sil/5
        [HttpPost, ActionName("Sil")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SilOnay(int id)
        {
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }

            // Hayvan silinince asi kayitlari ve randevulari da silinir (Cascade).
            FotografiSil(hayvan.FotografYolu);
            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();

            TempData["Basari"] = hayvan.Ad + " silindi.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Yardimci metotlar ----------------

        private void DogumTarihiniKontrolEt(EvcilHayvan hayvan)
        {
            if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden sonra olamaz.");
            }
        }

        private void FotografiKontrolEt(IFormFile? fotograf)
        {
            if (fotograf == null || fotograf.Length == 0)
            {
                return; // fotograf opsiyonel
            }

            string uzanti = Path.GetExtension(fotograf.FileName).ToLower();
            if (!IzinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError("FotografYolu", "Sadece .jpg, .jpeg veya .png dosyası yüklenebilir.");
            }
            if (fotograf.Length > EnBuyukDosyaBoyutu)
            {
                ModelState.AddModelError("FotografYolu", "Fotoğraf en fazla 2 MB olabilir.");
            }
        }

        // Fotografi wwwroot/uploads klasorune rastgele (Guid) bir adla kaydeder.
        // Kullanicinin verdigi dosya adini kullanmiyoruz; ayni ad cakismasi ve zararli adlar olmasin.
        private async Task<string?> FotografiKaydetAsync(IFormFile? fotograf)
        {
            if (fotograf == null || fotograf.Length == 0)
            {
                return null;
            }

            string klasor = Path.Combine(_ortam.WebRootPath, "uploads");
            Directory.CreateDirectory(klasor);

            string dosyaAdi = Guid.NewGuid().ToString() + Path.GetExtension(fotograf.FileName).ToLower();
            string tamYol = Path.Combine(klasor, dosyaAdi);

            using (var akis = new FileStream(tamYol, FileMode.Create))
            {
                await fotograf.CopyToAsync(akis);
            }

            return "/uploads/" + dosyaAdi;   // veritabanina sadece adres kaydedilir
        }

        private void FotografiSil(string? fotografYolu)
        {
            if (string.IsNullOrEmpty(fotografYolu))
            {
                return;
            }

            string tamYol = Path.Combine(_ortam.WebRootPath, fotografYolu.TrimStart('/'));
            if (System.IO.File.Exists(tamYol))
            {
                System.IO.File.Delete(tamYol);
            }
        }
    }
}
