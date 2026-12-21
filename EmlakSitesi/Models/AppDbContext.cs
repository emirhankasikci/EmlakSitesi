using Microsoft.EntityFrameworkCore;

namespace EmlakSitesi.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Ilan> Ilanlar { get; set; }
        public DbSet<Kategori> Kategoriler { get; set; }
        public DbSet<Lokasyon> Lokasyonlar { get; set; }
        public DbSet<Rol> Roller { get; set; }
        public DbSet<Kullanici> Kullanicilar { get; set; }
        public DbSet<Basvuru> Basvurular { get; set; }
        public DbSet<BasvuruBelge> BasvuruBelgeleri { get; set; }
        public DbSet<OdaSayisi> OdaSayilari { get; set; }
        public DbSet<KonutTipi> KonutTipleri { get; set; }
        public DbSet<ImarDurumu> ImarDurumlari { get; set; }
    }
}