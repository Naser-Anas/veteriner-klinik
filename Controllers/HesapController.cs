using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers
{
    // Kayit olma, giris ve cikis islemleri.
    public class HesapController : Controller
    {
        // UserManager: kullanici olusturma, role ekleme gibi islemler
        // SignInManager: giris / cikis (cookie olusturma) islemleri
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;
        private readonly SignInManager<Kullanici> _girisYoneticisi;

        public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
        {
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _girisYoneticisi = girisYoneticisi;
        }

        // GET: /Hesap/Kayit
        public IActionResult Kayit()
        {
            return View();
        }

        // POST: /Hesap/Kayit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            // Sunucu tarafi validation: Data Annotation kurallarina uymayan form geri doner.
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullanici = new Kullanici
            {
                UserName = model.Eposta,
                Email = model.Eposta,
                Ad = model.Ad,
                Soyad = model.Soyad
            };

            // Identity sifreyi duz metin olarak degil, hash'leyerek kaydeder.
            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);

            if (!sonuc.Succeeded)
            {
                // Ornek: "Bu e-posta zaten kullaniliyor" hatasi forma eklenir.
                foreach (var hata in sonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }
                return View(model);
            }

            // Kayit sayfasindan gelen herkes otomatik olarak "Uye" rolunu alir.
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Uye");

            // Kayittan sonra kullaniciyi dogrudan giris yapmis say.
            await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

            TempData["Basari"] = "Kaydınız oluşturuldu. Hoş geldiniz!";
            return RedirectToAction("Index", "Home");
        }

        // GET: /Hesap/Giris
        // returnUrl: kullanici korumali bir sayfaya girmeye calistiysa giristen sonra oraya doner.
        public IActionResult Giris(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Hesap/Giris
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kullanici adi olarak e-postayi kaydettigimiz icin e-posta ile giris yapilir.
            var sonuc = await _girisYoneticisi.PasswordSignInAsync(model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

            if (!sonuc.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(model);
            }

            // Url.IsLocalUrl: sadece kendi sitemizdeki adreslere yonlendir
            // (baska bir siteye yonlendirme saldirisini - open redirect - engeller).
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // POST: /Hesap/Cikis
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Cikis()
        {
            await _girisYoneticisi.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // Yetkisi olmayan bir sayfaya girilince gosterilir (ornek: Uye, admin paneline girerse).
        public IActionResult ErisimEngellendi()
        {
            return View();
        }
    }
}
