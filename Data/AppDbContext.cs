using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data
{
    // IdentityDbContext<Kullanici>: Identity tablolarini (AspNetUsers, AspNetRoles ...)
    // bizim tablolarimizla ayni veritabaninda olusturur.
    public class AppDbContext : IdentityDbContext<Kullanici>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Her DbSet veritabaninda bir tabloya karsilik gelir.
        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<VeterinerHizmet> VeterinerHizmetler { get; set; }
        public DbSet<Musaitlik> Musaitlikler { get; set; }
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarinin ayarlari icin bu satir mutlaka en basta cagrilmali.
            base.OnModelCreating(builder);

            // Ara tablonun birincil anahtari iki sutundan olusur (composite key).
            // Boylece ayni veteriner-hizmet ikilisi iki kez eklenemez.
            builder.Entity<VeterinerHizmet>()
                .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

            // SQLite'ta decimal turu yok; EF Core decimal'i metin olarak saklar ve
            // SUM gibi islemleri veritabaninda yapamaz. Rapor (Sum) calissin diye
            // ucretleri veritabaninda sayi (double) olarak sakliyoruz.
            builder.Entity<Hizmet>()
                .Property(h => h.Ucret)
                .HasConversion<double>();

            builder.Entity<Randevu>()
                .Property(r => r.Ucret)
                .HasConversion<double>();

            // Randevusu olan bir hizmet veya veteriner silinemesin (Restrict).
            // Aksi halde eski randevu kayitlari da otomatik silinirdi (Cascade).
            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
