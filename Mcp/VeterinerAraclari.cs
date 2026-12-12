using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp
{
    // MCP (Model Context Protocol) araclari.
    // Yapay zeka asistani (Claude Desktop, VS Code, MCP Inspector) bu metotlari "arac" olarak cagirabilir.
    // [McpServerToolType]: bu sinifin icindeki [McpServerTool] metotlari arac olarak yayinlanir.
    // Araclar is kurallarini TEKRAR YAZMAZ; MVC ve API'nin kullandigi RandevuServisi ve AsiServisi'ni cagirir.
    [McpServerToolType]
    public class VeterinerAraclari
    {
        private readonly AppDbContext _db;
        private readonly RandevuServisi _randevuServisi;
        private readonly AsiServisi _asiServisi;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VeterinerAraclari(AppDbContext db, RandevuServisi randevuServisi, AsiServisi asiServisi, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
            _httpContextAccessor = httpContextAccessor;
        }

        // Istegi yapan kullanici: /mcp ucu bearer token ile korunuyor,
        // token'dan cozulen kullanici bilgisi HttpContext.User icinde gelir.
        private string? KullaniciId()
        {
            return _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // Kullanicinin SADECE KENDI hayvanlari arasindan isme gore arar (buyuk/kucuk harf farketmez).
        private async Task<EvcilHayvan?> KendiHayvaniniBulAsync(string kullaniciId, string hayvanAdi)
        {
            var hayvanlar = await _db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).ToListAsync();
            return hayvanlar.FirstOrDefault(h => string.Equals(h.Ad.Trim(), hayvanAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));
        }

        // ---------------- 1) uygun_saatler ----------------
        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Verilen tarihte, seçilen hizmet için boş olan veterinerleri ve randevu saatlerini listeler.")]
        public async Task<string> UygunSaatler(
            [Description("Hizmet Id'si. Bilinmiyorsa 0 gönderilirse hizmet listesi döner.")] int hizmetId,
            [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-21")] string tarih)
        {
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return "Hizmet bulunamadı. Geçerli hizmetler: " + await HizmetListesiAsync();
            }

            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            {
                return "Tarih yyyy-MM-dd biçiminde olmalıdır. Örnek: 2026-12-21";
            }

            // Hesaplama RandevuServisi'nde (MVC ve API ile ayni kod)
            var uygunlar = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);

            if (uygunlar.Count == 0)
            {
                return gun.ToString("dd.MM.yyyy") + " tarihinde " + hizmet.Ad + " için boş saat yok.";
            }

            var metin = new StringBuilder();
            metin.AppendLine(gun.ToString("dd.MM.yyyy") + " - " + hizmet.Ad + " (" + hizmet.SureDakika + " dk, " + hizmet.Ucret.ToString("0.00") + " TL) için uygun saatler:");
            foreach (var vet in uygunlar)
            {
                metin.AppendLine("- " + vet.AdSoyad + " (veterinerId: " + vet.VeterinerId + ", " + vet.UzmanlikAlani + "): " +
                                 string.Join(", ", vet.Saatler.Select(s => s.ToString("HH:mm"))));
            }
            return metin.ToString();
        }

        // ---------------- 2) asi_takvimi ----------------
        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Giriş yapan kullanıcının bu isimdeki evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
        public async Task<string> AsiTakvimi(
            [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
        {
            string? kullaniciId = KullaniciId();
            if (kullaniciId == null)
            {
                return "Kullanıcı bulunamadı. Geçerli bir token ile bağlanın.";
            }

            // YETKI: sadece kendi hayvanlari arasinda aranir; baskasinin hayvani bulunamaz.
            var hayvan = await KendiHayvaniniBulAsync(kullaniciId, hayvanAdi);
            if (hayvan == null)
            {
                return "'" + hayvanAdi + "' adında bir hayvanınız yok. Hayvanlarınız: " + await HayvanAdlariAsync(kullaniciId);
            }

            var takvim = await _asiServisi.AsiTakviminiGetirAsync(hayvan.Id);

            var metin = new StringBuilder();
            metin.AppendLine(hayvan.Ad + " (" + hayvan.Tur + ", " + hayvan.Irk + ") aşı takvimi");

            metin.AppendLine("Yaklaşan aşılar:");
            if (takvim!.YaklasanAsilar.Count == 0)
            {
                metin.AppendLine("- Yaklaşan aşı yok.");
            }
            foreach (var asi in takvim.YaklasanAsilar)
            {
                metin.AppendLine("- " + asi.AsiAdi + ": " + asi.SonrakiDozTarihi?.ToString("dd.MM.yyyy"));
            }

            metin.AppendLine("Geçmiş aşılar:");
            if (takvim.GecmisAsilar.Count == 0)
            {
                metin.AppendLine("- Aşı kaydı yok.");
            }
            foreach (var asi in takvim.GecmisAsilar)
            {
                metin.AppendLine("- " + asi.AsiAdi + ": " + asi.YapildigiTarih.ToString("dd.MM.yyyy") +
                                 (asi.SonrakiDozTarihi != null ? " (sonraki doz " + asi.SonrakiDozTarihi.Value.ToString("dd.MM.yyyy") + ")" : ""));
            }
            return metin.ToString();
        }

        // ---------------- 3) randevu_olustur (veri YAZAN arac) ----------------
        [McpServerTool(Name = "randevu_olustur", Destructive = false)]
        [Description("Giriş yapan kullanıcının hayvanı için 'Bekliyor' durumunda randevu oluşturur. Uygun değilse nedenini açıklar.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
            [Description("Hizmet Id'si")] int hizmetId,
            [Description("Veteriner Id'si (uygun_saatler aracının cevabında yazar)")] int veterinerId,
            [Description("Randevu başlangıcı, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-21 14:00")] string tarihSaat)
        {
            string? kullaniciId = KullaniciId();
            if (kullaniciId == null)
            {
                return "Kullanıcı bulunamadı. Geçerli bir token ile bağlanın.";
            }

            var hayvan = await KendiHayvaniniBulAsync(kullaniciId, hayvanAdi);
            if (hayvan == null)
            {
                return "'" + hayvanAdi + "' adında bir hayvanınız yok. Hayvanlarınız: " + await HayvanAdlariAsync(kullaniciId);
            }

            if (!DateTime.TryParseExact(tarihSaat, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            {
                return "Tarih ve saat yyyy-MM-dd HH:mm biçiminde olmalıdır. Örnek: 2026-12-21 14:00";
            }

            // Cakisma, musaitlik, klinik saatleri vb. tum kontroller RandevuServisi'nde.
            var sonuc = await _randevuServisi.RandevuOlusturAsync(kullaniciId, hayvan.Id, hizmetId, veterinerId, baslangic);

            if (!sonuc.Basarili)
            {
                return "Randevu oluşturulamadı: " + sonuc.Mesaj;
            }

            var r = sonuc.Randevu!;
            return sonuc.Mesaj + " Randevu No: " + r.Id + ", " + hayvan.Ad + ", " +
                   r.BaslangicZamani.ToString("dd.MM.yyyy HH:mm") + "-" + r.BitisZamani.ToString("HH:mm") +
                   ", ücret: " + r.Ucret.ToString("0.00") + " TL, durum: Bekliyor.";
        }

        // ---------------- 4) hayvanlarim ----------------
        [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
        [Description("Giriş yapan kullanıcının kayıtlı evcil hayvanlarını listeler.")]
        public async Task<string> Hayvanlarim()
        {
            string? kullaniciId = KullaniciId();
            if (kullaniciId == null)
            {
                return "Kullanıcı bulunamadı. Geçerli bir token ile bağlanın.";
            }

            var hayvanlar = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == kullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            if (hayvanlar.Count == 0)
            {
                return "Kayıtlı hayvanınız yok.";
            }

            var metin = new StringBuilder("Hayvanlarınız:\n");
            foreach (var h in hayvanlar)
            {
                metin.AppendLine("- " + h.Ad + " (" + h.Tur + ", " + h.Irk + ", doğum: " + h.DogumTarihi.ToString("dd.MM.yyyy") + ", " + h.Kilo + " kg)");
            }
            return metin.ToString();
        }

        // ---------------- yardimcilar ----------------

        private async Task<string> HizmetListesiAsync()
        {
            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Id).ToListAsync();
            return string.Join(", ", hizmetler.Select(h => h.Id + "=" + h.Ad + " (" + h.SureDakika + " dk)"));
        }

        private async Task<string> HayvanAdlariAsync(string kullaniciId)
        {
            var adlar = await _db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId).Select(h => h.Ad).ToListAsync();
            return adlar.Count == 0 ? "(kayıtlı hayvan yok)" : string.Join(", ", adlar);
        }
    }
}
