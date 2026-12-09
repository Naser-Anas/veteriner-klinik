using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    // Bir hayvanin asi takvimi: gecmis asilari ve yaklasan asilari
    public class AsiTakvimi
    {
        public EvcilHayvan Hayvan { get; set; } = null!;
        public List<AsiKaydi> GecmisAsilar { get; set; } = new();
        public List<AsiKaydi> YaklasanAsilar { get; set; } = new();
    }

    // Asi ile ilgili is kurallari. MVC sayfalari, REST API ve MCP araclari bu servisi ortak kullanir.
    public class AsiServisi
    {
        private readonly AppDbContext _db;

        public AsiServisi(AppDbContext db)
        {
            _db = db;
        }

        // Hayvanin gecmis ve yaklasan asilarini getirir. Hayvan yoksa null doner.
        public async Task<AsiTakvimi?> AsiTakviminiGetirAsync(int hayvanId)
        {
            var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId);
            if (hayvan == null)
            {
                return null;
            }

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            // Gecmis asilar: yapilmis tum asilar, en yeni en ustte
            var gecmis = await _db.AsiKayitlari
                .Where(a => a.EvcilHayvanId == hayvanId)
                .OrderByDescending(a => a.YapildigiTarih)
                .ToListAsync();

            // Yaklasan asilar: sonraki doz tarihi bugun veya sonrasi olanlar, en yakin en ustte
            var yaklasan = await _db.AsiKayitlari
                .Where(a => a.EvcilHayvanId == hayvanId && a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToListAsync();

            return new AsiTakvimi
            {
                Hayvan = hayvan,
                GecmisAsilar = gecmis,
                YaklasanAsilar = yaklasan
            };
        }

        // YETKI KONTROLU: Bu kullanici bu hayvanin asi bilgilerine erisebilir mi?
        //  - Admin: her hayvana
        //  - Uye: sadece kendi hayvanina
        //  - Veteriner: sadece muayene ettigi (onaylanmis veya tamamlanmis randevusu olan) hayvana
        public async Task<bool> HayvanaErisebilirMiAsync(int hayvanId, ClaimsPrincipal kullanici)
        {
            string? kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            if (kullaniciId == null)
            {
                return false;
            }

            if (kullanici.IsInRole("Admin"))
            {
                return true;
            }

            if (kullanici.IsInRole("Uye"))
            {
                bool sahibiMi = await _db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == kullaniciId);
                if (sahibiMi)
                {
                    return true;
                }
            }

            if (kullanici.IsInRole("Veteriner"))
            {
                bool muayeneEttiMi = await _db.Randevular.AnyAsync(r =>
                    r.EvcilHayvanId == hayvanId &&
                    r.Veteriner!.KullaniciId == kullaniciId &&
                    (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi));
                if (muayeneEttiMi)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
