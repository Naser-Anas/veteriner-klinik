using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services
{
    // Raporlar. Admin paneli ve REST API ayni raporu bu servisten alir.
    public class RaporServisi
    {
        private readonly AppDbContext _db;

        public RaporServisi(AppDbContext db)
        {
            _db = db;
        }

        // Hizmet turune gore randevu sayisi ve ciro.
        // Reddedilen randevular sayilmaz. Tarih verilirse o aralik filtrelenir.
        public async Task<List<HizmetOzetDto>> HizmetOzetiGetirAsync(DateOnly? baslangic, DateOnly? bitis)
        {
            var sorgu = _db.Randevular.Where(r => r.Durum != RandevuDurumu.Reddedildi);

            if (baslangic != null)
            {
                DateTime bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
            }

            if (bitis != null)
            {
                // Bitis gunu de dahil olsun diye ertesi gunun basindan kucuk olanlari aliyoruz
                DateTime bit = bitis.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
                sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
            }

            // LINQ GroupBy: randevulari hizmet adina gore grupla,
            // her grup icin Count (randevu sayisi) ve Sum (toplam ucret) hesapla.
            var rapor = await sorgu
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new HizmetOzetDto
                {
                    HizmetAdi = g.Key,
                    RandevuSayisi = g.Count(),
                    Ciro = g.Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.Ciro)
                .ToListAsync();

            return rapor;
        }
    }
}
