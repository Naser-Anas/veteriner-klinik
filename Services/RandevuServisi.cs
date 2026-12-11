using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    // Randevu islemlerinin sonucu. Hata durumunda exception firlatmak yerine
    // Basarili = false ve kullaniciya gosterilecek Turkce bir Mesaj donduruyoruz.
    public class RandevuSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public Randevu? Randevu { get; set; }

        public static RandevuSonucu Hata(string mesaj)
        {
            return new RandevuSonucu { Basarili = false, Mesaj = mesaj };
        }

        public static RandevuSonucu Tamam(string mesaj, Randevu randevu)
        {
            return new RandevuSonucu { Basarili = true, Mesaj = mesaj, Randevu = randevu };
        }
    }

    // Bir veterinerin belirli bir gundeki bos saatleri
    public class UygunVeteriner
    {
        public int VeterinerId { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<DateTime> Saatler { get; set; } = new();
    }

    // RANDEVU IS KURALLARI: cakisma kontrolu, uygun saat hesaplama ve durum gecisleri.
    // MVC sayfalari, REST API ve MCP araclari randevu islemlerini SADECE bu servis uzerinden yapar.
    public class RandevuServisi
    {
        private readonly AppDbContext _db;

        // Uygun saatler 15 dakikalik adimlarla listelenir (09:00, 09:15, 09:30 ...)
        private const int SaatAdimiDakika = 15;

        public RandevuServisi(AppDbContext db)
        {
            _db = db;
        }

        // Iki zaman araligi cakisiyor mu?
        // Formul: yeniBaslangic < mevcutBitis VE yeniBitis > mevcutBaslangic
        // Ornek: 10:00-10:20 ile 10:15-10:30 cakisir; 10:00-10:20 ile 10:20-10:40 cakismaz.
        private static bool Cakisiyor(DateTime yeniBaslangic, DateTime yeniBitis, Randevu mevcut)
        {
            return yeniBaslangic < mevcut.BitisZamani && yeniBitis > mevcut.BaslangicZamani;
        }

        // ================= RANDEVU OLUSTURMA =================

        // sahipId: giris yapan kullanici. Hayvan bu kullaniciya ait degilse randevu olusturulmaz.
        public async Task<RandevuSonucu> RandevuOlusturAsync(string sahipId, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic)
        {
            // Yetki: hayvan giris yapan kullanicinin mi? (IDOR korumasi)
            var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == sahipId);
            if (hayvan == null)
            {
                return RandevuSonucu.Hata("Evcil hayvan bulunamadı.");
            }

            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return RandevuSonucu.Hata("Hizmet bulunamadı.");
            }

            // Tum kurallari sirayla kontrol et; bir sorun varsa nedenini aciklayan mesaj doner.
            string? hata = await UygunlukKontrolEtAsync(hayvanId, hizmet, veterinerId, baslangic, null);
            if (hata != null)
            {
                return RandevuSonucu.Hata(hata);
            }

            // 8) Her sey uygun: randevu "Bekliyor" durumunda kaydedilir.
            var randevu = new Randevu
            {
                EvcilHayvanId = hayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                BaslangicZamani = baslangic,
                BitisZamani = baslangic.AddMinutes(hizmet.SureDakika),
                Ucret = hizmet.Ucret,                 // randevu anindaki ucret kopyalanir
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.Now
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevunuz oluşturuldu. Veteriner onayı bekleniyor.", randevu);
        }

        // Randevu kurallari (sirasi odevdeki gibidir). Sorun yoksa null, varsa hata mesaji doner.
        // haricRandevuId: randevu guncellenirken kendisiyle cakisma sayilmasin diye disarida birakilir.
        private async Task<string?> UygunlukKontrolEtAsync(int hayvanId, Hizmet hizmet, int veterinerId, DateTime baslangic, int? haricRandevuId)
        {
            // 1) Tarih gecmiste olamaz.
            if (baslangic <= DateTime.Now)
            {
                return "Geçmiş bir tarih veya saate randevu alınamaz.";
            }

            // 2) Secilen veteriner bu hizmeti verebiliyor mu?
            var veteriner = await _db.Veterinerler.FindAsync(veterinerId);
            if (veteriner == null)
            {
                return "Veteriner bulunamadı.";
            }

            bool hizmetiVeriyor = await _db.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmet.Id);
            if (!hizmetiVeriyor)
            {
                return veteriner.AdSoyad + " \"" + hizmet.Ad + "\" hizmetini vermiyor.";
            }

            // 3) Bitis zamani = baslangic + hizmet suresi. Cakisma hesabinda hizmet suresi boylece dahil olur.
            DateTime bitis = baslangic.AddMinutes(hizmet.SureDakika);
            TimeOnly baslangicSaati = TimeOnly.FromDateTime(baslangic);
            TimeOnly bitisSaati = TimeOnly.FromDateTime(bitis);

            // 4) Randevu klinik calisma saatleri icinde mi?
            var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
            if (klinik != null)
            {
                bool ayniGunBitiyor = bitis.Date == baslangic.Date;
                if (!ayniGunBitiyor || baslangicSaati < klinik.AcilisSaati || bitisSaati > klinik.KapanisSaati)
                {
                    return "Randevu klinik çalışma saatleri (" + klinik.AcilisSaati.ToString("HH:mm") + " - " +
                           klinik.KapanisSaati.ToString("HH:mm") + ") içinde olmalıdır. Bu hizmet " +
                           hizmet.SureDakika + " dakika sürer.";
                }
            }

            // 5) Randevu, veterinerin o gune ait musaitlik araliginin TAMAMEN icinde mi?
            var gunlukMusaitlikler = await _db.Musaitlikler
                .Where(m => m.VeterinerId == veterinerId && m.Gun == baslangic.DayOfWeek)
                .ToListAsync();

            bool musaitAraligaSigiyor = gunlukMusaitlikler
                .Any(m => m.BaslangicSaati <= baslangicSaati && m.BitisSaati >= bitisSaati);

            if (!musaitAraligaSigiyor)
            {
                if (gunlukMusaitlikler.Count == 0)
                {
                    return veteriner.AdSoyad + " " + GunYardimcisi.TurkceAd(baslangic.DayOfWeek) + " günleri çalışmıyor.";
                }

                var araliklar = gunlukMusaitlikler
                    .OrderBy(m => m.BaslangicSaati)
                    .Select(m => m.BaslangicSaati.ToString("HH:mm") + "-" + m.BitisSaati.ToString("HH:mm"));
                return veteriner.AdSoyad + " bu saatte müsait değil (" + hizmet.SureDakika + " dk süren hizmet " +
                       baslangicSaati.ToString("HH:mm") + "-" + bitisSaati.ToString("HH:mm") + " arasına denk geliyor). " +
                       "O günkü çalışma saatleri: " + string.Join(", ", araliklar) + ".";
            }

            // 6) Veterinerin ayni saatlerde "Reddedildi" disinda baska bir randevusu var mi?
            var veterinerinRandevulari = await _db.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.Durum != RandevuDurumu.Reddedildi
                         && r.Id != haricRandevuId
                         && r.BaslangicZamani < bitis
                         && r.BitisZamani > baslangic)
                .ToListAsync();

            if (veterinerinRandevulari.Count > 0)
            {
                var dolu = veterinerinRandevulari[0];
                return veteriner.AdSoyad + " " + dolu.BaslangicZamani.ToString("HH:mm") + " - " +
                       dolu.BitisZamani.ToString("HH:mm") + " arasında başka bir randevuda. " +
                       "Lütfen başka bir saat seçin.";
            }

            // 7) Ayni hayvanin ayni saatlerde baska bir randevusu var mi?
            var hayvaninRandevulari = await _db.Randevular
                .Where(r => r.EvcilHayvanId == hayvanId
                         && r.Durum != RandevuDurumu.Reddedildi
                         && r.Id != haricRandevuId
                         && r.BaslangicZamani < bitis
                         && r.BitisZamani > baslangic)
                .ToListAsync();

            if (hayvaninRandevulari.Count > 0)
            {
                var dolu = hayvaninRandevulari[0];
                return "Bu hayvanın " + dolu.BaslangicZamani.ToString("HH:mm") + " - " +
                       dolu.BitisZamani.ToString("HH:mm") + " arasında zaten bir randevusu var.";
            }

            return null; // tum kontroller gecti
        }

        // ================= UYGUN SAATLER =================

        // Bir hizmet icin, verilen tarihte bos olan veterinerleri ve saatlerini listeler.
        // veterinerId verilirse sadece o veteriner icin hesaplar.
        public async Task<List<UygunVeteriner>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
        {
            var sonuc = new List<UygunVeteriner>();

            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return sonuc;
            }

            var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();

            // Bu hizmeti verebilen veterinerler (ve o gunku musaitlikleri)
            var sorgu = _db.Veterinerler
                .Include(v => v.Musaitlikler)
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId));

            if (veterinerId != null)
            {
                sorgu = sorgu.Where(v => v.Id == veterinerId);
            }

            var veterinerler = await sorgu.OrderBy(v => v.Ad).ToListAsync();

            DateTime gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
            DateTime gunSonu = gunBasi.AddDays(1);

            foreach (var veteriner in veterinerler)
            {
                // Veterinerin o gunku dolu randevulari (reddedilenler bos sayilir)
                var randevular = await _db.Randevular
                    .Where(r => r.VeterinerId == veteriner.Id
                             && r.Durum != RandevuDurumu.Reddedildi
                             && r.BaslangicZamani >= gunBasi
                             && r.BaslangicZamani < gunSonu)
                    .ToListAsync();

                var saatler = new List<DateTime>();

                foreach (var musaitlik in veteriner.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek))
                {
                    // Musaitlik araligini klinik saatleriyle sinirla
                    TimeOnly baslangicSaati = musaitlik.BaslangicSaati;
                    TimeOnly bitisSaati = musaitlik.BitisSaati;
                    if (klinik != null)
                    {
                        if (klinik.AcilisSaati > baslangicSaati) baslangicSaati = klinik.AcilisSaati;
                        if (klinik.KapanisSaati < bitisSaati) bitisSaati = klinik.KapanisSaati;
                    }

                    DateTime aday = tarih.ToDateTime(baslangicSaati);
                    DateTime sinir = tarih.ToDateTime(bitisSaati);

                    // Hizmet suresi araliga sigdigi surece 15'er dakika ilerle
                    while (aday.AddMinutes(hizmet.SureDakika) <= sinir)
                    {
                        DateTime adayBitis = aday.AddMinutes(hizmet.SureDakika);
                        bool gecmisteMi = aday <= DateTime.Now;
                        bool doluMu = randevular.Any(r => Cakisiyor(aday, adayBitis, r));

                        if (!gecmisteMi && !doluMu)
                        {
                            saatler.Add(aday);
                        }
                        aday = aday.AddMinutes(SaatAdimiDakika);
                    }
                }

                if (saatler.Count > 0)
                {
                    sonuc.Add(new UygunVeteriner
                    {
                        VeterinerId = veteriner.Id,
                        AdSoyad = veteriner.AdSoyad,
                        UzmanlikAlani = veteriner.UzmanlikAlani,
                        Saatler = saatler.OrderBy(s => s).ToList()
                    });
                }
            }

            return sonuc;
        }

        // ================= UYE: GUNCELLEME VE IPTAL =================

        // Uye, bekleyen veya onaylanmis randevusunun tarih/saatini degistirebilir.
        // Degisen randevu tekrar onay bekler.
        public async Task<RandevuSonucu> RandevuGuncelleAsync(int randevuId, string sahipId, DateTime yeniBaslangic)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);

            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }

            if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
            {
                return RandevuSonucu.Hata("Sadece bekleyen veya onaylanmış randevular değiştirilebilir.");
            }

            string? hata = await UygunlukKontrolEtAsync(randevu.EvcilHayvanId, randevu.Hizmet!, randevu.VeterinerId, yeniBaslangic, randevu.Id);
            if (hata != null)
            {
                return RandevuSonucu.Hata(hata);
            }

            randevu.BaslangicZamani = yeniBaslangic;
            randevu.BitisZamani = yeniBaslangic.AddMinutes(randevu.Hizmet!.SureDakika);
            randevu.Durum = RandevuDurumu.Bekliyor;
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevu güncellendi ve tekrar onaya gönderildi.", randevu);
        }

        // Uye, gelecekteki bekleyen veya onaylanmis randevusunu iptal edebilir (kayit silinir).
        public async Task<RandevuSonucu> IptalEtAsync(int randevuId, string sahipId)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);

            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.BaslangicZamani <= DateTime.Now)
            {
                return RandevuSonucu.Hata("Tamamlanmış veya zamanı geçmiş randevular iptal edilemez.");
            }

            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();

            return RandevuSonucu.Tamam("Randevu iptal edildi.", randevu);
        }

        // ================= DURUM GECISLERI (Veteriner / Admin) =================
        // Bekliyor -> Onaylandi, Bekliyor -> Reddedildi, Onaylandi -> Tamamlandi

        public async Task<RandevuSonucu> OnaylaAsync(int randevuId)
        {
            var randevu = await _db.Randevular.FindAsync(randevuId);
            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return RandevuSonucu.Hata("Sadece bekleyen randevular onaylanabilir.");
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();
            return RandevuSonucu.Tamam("Randevu onaylandı.", randevu);
        }

        public async Task<RandevuSonucu> ReddetAsync(int randevuId)
        {
            var randevu = await _db.Randevular.FindAsync(randevuId);
            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return RandevuSonucu.Hata("Sadece bekleyen randevular reddedilebilir.");
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _db.SaveChangesAsync();
            return RandevuSonucu.Tamam("Randevu reddedildi.", randevu);
        }

        public async Task<RandevuSonucu> TamamlaAsync(int randevuId, string? muayeneNotu)
        {
            var randevu = await _db.Randevular.FindAsync(randevuId);
            if (randevu == null)
            {
                return RandevuSonucu.Hata("Randevu bulunamadı.");
            }
            if (randevu.Durum != RandevuDurumu.Onaylandi)
            {
                return RandevuSonucu.Hata("Sadece onaylanmış randevular tamamlanabilir.");
            }

            randevu.Durum = RandevuDurumu.Tamamlandi;
            randevu.MuayeneNotu = muayeneNotu;
            await _db.SaveChangesAsync();
            return RandevuSonucu.Tamam("Randevu tamamlandı ve muayene notu kaydedildi.", randevu);
        }
    }
}
