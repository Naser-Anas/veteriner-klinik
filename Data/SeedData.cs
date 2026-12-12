using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    // Uygulama ilk acildiginda veritabanina baslangic verilerini ekler.
    public static class SeedData
    {
        // TODO: Kendi ogrenci numaranla degistir (ornek: b221210001@sakarya.edu.tr).
        // Not: Veritabani bir kez olustuktan sonra degistirirsen veteriner.db dosyasini silip
        // uygulamayi yeniden calistirman gerekir.
        public const string AdminEposta = "ogrencino@sakarya.edu.tr";
        public const string AdminSifre = "sau";

        public static async Task OlusturAsync(IServiceProvider servisler)
        {
            var db = servisler.GetRequiredService<AppDbContext>();
            var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
            var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();

            // Migration'lari uygula: veritabani yoksa olusturur, eksik tablo varsa ekler.
            await db.Database.MigrateAsync();

            // 1) Roller
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await rolYoneticisi.RoleExistsAsync(rol))
                {
                    await rolYoneticisi.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2) Admin hesabi
            await KullaniciOlusturAsync(kullaniciYoneticisi, AdminEposta, AdminSifre, "Admin", "Kullanici", "Admin");

            // Hizmet tablosu doluysa seed daha once yapilmistir; tekrar ekleme.
            if (await db.Hizmetler.AnyAsync())
            {
                return;
            }

            // 3) Klinik bilgisi (tek klinik)
            db.Klinikler.Add(new Klinik
            {
                Ad = "Patiler Veteriner Kliniği",
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0)
            });

            // 4) Hizmetler
            var muayene = new Hizmet { Ad = "Muayene", SureDakika = 20, Ucret = 500, Aciklama = "Genel sağlık kontrolü" };
            var asi = new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 400, Aciklama = "Karma, kuduz, iç-dış parazit vb." };
            var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", SureDakika = 90, Ucret = 3000, Aciklama = "Ameliyat öncesi muayene gerekir" };
            var disTemizligi = new Hizmet { Ad = "Diş Temizliği", SureDakika = 45, Ucret = 1500, Aciklama = "Diş taşı temizliği" };
            var tiras = new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 800, Aciklama = "Tüy kesimi, tırnak kesimi, banyo" };
            db.Hizmetler.AddRange(muayene, asi, kisirlastirma, disTemizligi, tiras);

            // 5) Veterinerler: her biri icin once giris yapabilecegi bir kullanici hesabi olusturulur.
            var ayseHesap = await KullaniciOlusturAsync(kullaniciYoneticisi, "ayse@vetklinik.com", "vet123", "Ayşe", "Yılmaz", "Veteriner");
            var mehmetHesap = await KullaniciOlusturAsync(kullaniciYoneticisi, "mehmet@vetklinik.com", "vet123", "Mehmet", "Demir", "Veteriner");
            var zeynepHesap = await KullaniciOlusturAsync(kullaniciYoneticisi, "zeynep@vetklinik.com", "vet123", "Zeynep", "Kaya", "Veteriner");

            var ayse = new Veteriner { Ad = "Ayşe", Soyad = "Yılmaz", UzmanlikAlani = "Küçük Hayvan, Dermatoloji", KullaniciId = ayseHesap.Id };
            var mehmet = new Veteriner { Ad = "Mehmet", Soyad = "Demir", UzmanlikAlani = "Cerrahi", KullaniciId = mehmetHesap.Id };
            var zeynep = new Veteriner { Ad = "Zeynep", Soyad = "Kaya", UzmanlikAlani = "Egzotik Hayvan, Küçük Hayvan", KullaniciId = zeynepHesap.Id };
            db.Veterinerler.AddRange(ayse, mehmet, zeynep);

            // 6) Hangi veteriner hangi hizmeti verebilir (coka-cok)
            db.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { Veteriner = ayse, Hizmet = muayene },
                new VeterinerHizmet { Veteriner = ayse, Hizmet = asi },
                new VeterinerHizmet { Veteriner = ayse, Hizmet = tiras },
                new VeterinerHizmet { Veteriner = mehmet, Hizmet = muayene },
                new VeterinerHizmet { Veteriner = mehmet, Hizmet = kisirlastirma },
                new VeterinerHizmet { Veteriner = mehmet, Hizmet = disTemizligi },
                new VeterinerHizmet { Veteriner = zeynep, Hizmet = muayene },
                new VeterinerHizmet { Veteriner = zeynep, Hizmet = asi },
                new VeterinerHizmet { Veteriner = zeynep, Hizmet = disTemizligi }
            );

            // 7) Musaitlikler: Ayse ve Mehmet hafta ici 09-17, Zeynep Sali/Persembe/Cumartesi 10-16
            DayOfWeek[] haftaIci = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
            foreach (var gun in haftaIci)
            {
                db.Musaitlikler.Add(new Musaitlik { Veteriner = ayse, Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });
                db.Musaitlikler.Add(new Musaitlik { Veteriner = mehmet, Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });
            }

            DayOfWeek[] zeynepGunleri = { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday };
            foreach (var gun in zeynepGunleri)
            {
                db.Musaitlikler.Add(new Musaitlik { Veteriner = zeynep, Gun = gun, BaslangicSaati = new TimeOnly(10, 0), BitisSaati = new TimeOnly(16, 0) });
            }

            // 8) Sunum ve MCP denemesi icin ornek bir uye, hayvani ve asi kayitlari
            //    (Odevdeki ornek soru: "Pamuk'un bir sonraki asisi ne zaman?")
            var uyeHesap = await KullaniciOlusturAsync(kullaniciYoneticisi, "uye@test.com", "uye123", "Deneme", "Üye", "Uye");
            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = new DateOnly(2022, 5, 1),
                Kilo = 4.5,
                SahipId = uyeHesap.Id
            };
            db.EvcilHayvanlar.Add(pamuk);
            db.AsiKayitlari.AddRange(
                new AsiKaydi { EvcilHayvan = pamuk, AsiAdi = "Karma Aşı", YapildigiTarih = new DateOnly(2026, 6, 1), SonrakiDozTarihi = new DateOnly(2027, 6, 1) },
                new AsiKaydi { EvcilHayvan = pamuk, AsiAdi = "Kuduz", YapildigiTarih = new DateOnly(2026, 1, 15), SonrakiDozTarihi = new DateOnly(2027, 1, 15) }
            );

            await db.SaveChangesAsync();
        }

        // Kullanici yoksa olusturur ve role ekler; varsa mevcut kullaniciyi dondurur.
        private static async Task<Kullanici> KullaniciOlusturAsync(UserManager<Kullanici> kullaniciYoneticisi,
            string eposta, string sifre, string ad, string soyad, string rol)
        {
            var kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
            if (kullanici != null)
            {
                return kullanici;
            }

            kullanici = new Kullanici
            {
                UserName = eposta,      // Giriste e-posta kullanildigi icin kullanici adi = e-posta
                Email = eposta,
                EmailConfirmed = true,
                Ad = ad,
                Soyad = soyad
            };

            var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                // Seed sirasinda hata olursa uygulama acilmasin, sebebi gorunsun.
                throw new Exception("Seed kullanicisi olusturulamadi: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            }

            await kullaniciYoneticisi.AddToRoleAsync(kullanici, rol);
            return kullanici;
        }
    }
}
