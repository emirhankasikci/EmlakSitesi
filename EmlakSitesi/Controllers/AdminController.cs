using System;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmlakSitesi.Models;

namespace EmlakSitesi.Controllers
{
    [YonetimGerekli]
    public class AdminController : BaseController
    {
        public AdminController(AppDbContext context, IWebHostEnvironment env) : base(context, env) { }

        public IActionResult BildirimSil(string tur)
        {
            var anahtar = tur switch { "ilan" => "IlanBildirimGizli", "basvuru" => "BasvuruBildirimGizli", "talep" => "TalepBildirimGizli", _ => null };
            if (anahtar != null) HttpContext.Session.SetString(anahtar, "1");
            return RedirectToAction("Index", "Home");
        }

        public IActionResult GelenIlanIstekleri() =>
            View(IlanSorgu().Where(i => i.OnayDurumu == "Onay Bekliyor" || i.OnayDurumu == "Reddedildi").OrderByDescending(i => i.IlanId).ToList());

        [HttpPost]
        public IActionResult IlanKarar(int ilanId, string karar, string? redSecenek, string? redAciklamasi)
        {
            var ilan = _context.Ilanlar.Find(ilanId);
            if (ilan == null || ilan.IsDeleted) return NotFound();

            bool onay = karar == "Onaylandı";
            ilan.OnayDurumu = onay ? "Onaylandı" : "Reddedildi";
            ilan.IsOnayli = onay;
            ilan.RedAciklamasi = onay ? null : RedSebebiOlustur(redSecenek, redAciklamasi);
            _context.SaveChanges();
            return Mesajla("GelenIlanIstekleri", onay ? $"'{ilan.Baslik}' ilanı yayına alındı!" : $"'{ilan.Baslik}' ilanı reddedildi.");
        }

        public IActionResult IlanIstekSil(int id) => IlanDurumDegistir(id, true, "GelenIlanIstekleri", null, "İlan isteği çöp kutusuna taşındı.");
        public IActionResult Sil(int id) => IlanDurumDegistir(id, true, "Index", "Home", "İlan çöp kutusuna taşındı.");
        [HttpPost] public IActionResult IlanGeriYukle(int id) => IlanDurumDegistir(id, false, "Index", "Home", "İlan geri yüklendi!");

        public IActionResult TumIlanIstekleriniSil()
        {
            var liste = _context.Ilanlar.Where(i => !i.IsDeleted && (i.OnayDurumu == "Onay Bekliyor" || i.OnayDurumu == "Reddedildi")).ToList();
            var simdi = DateTime.Now;
            liste.ForEach(i => { i.IsDeleted = true; i.DeletedAt = simdi; });
            if (liste.Any()) _context.SaveChanges();
            return Mesajla("GelenIlanIstekleri", "Tüm ilan istekleri çöp kutusuna taşındı.");
        }

        public IActionResult GelenBasvurular(string? durumFiltre, string? arama)
        {
            ViewBag.SeciliDurum = durumFiltre;
            ViewBag.Arama = arama;
            return View(BasvuruFiltrele(BasvuruSorgu(), durumFiltre, arama).OrderByDescending(b => b.BasvuruTarihi).ToList());
        }

        [HttpPost]
        public IActionResult BasvuruKarar(int basvuruId, string karar, string? redSecenek, string? redAciklamasi)
        {
            var b = _context.Basvurular.Find(basvuruId);
            if (b == null || b.IsDeleted) return NotFound();

            bool onay = karar == "Onaylandı";
            b.Durum = karar;
            b.RedAciklamasi = onay ? null : RedSebebiOlustur(redSecenek, redAciklamasi);
            _context.SaveChanges();
            return Mesajla("GelenBasvurular", onay ? $"{b.KullaniciAdi} başvurusu onaylandı!" : $"{b.KullaniciAdi} başvurusu reddedildi.");
        }

        public IActionResult BasvuruSil(int id) => BasvuruDurumDegistir(id, true, "Başvuru çöp kutusuna taşındı.");
        [HttpPost] public IActionResult BasvuruGeriYukle(int id) => BasvuruDurumDegistir(id, false, "Başvuru geri yüklendi!");

        public IActionResult TumBasvurulariSil()
        {
            var liste = _context.Basvurular.Where(b => !b.IsDeleted).ToList();
            var simdi = DateTime.Now;
            liste.ForEach(b => { b.IsDeleted = true; b.DeletedAt = simdi; });
            if (liste.Any()) _context.SaveChanges();
            return Mesajla("GelenBasvurular", "Tüm başvurular çöp kutusuna taşındı.");
        }

        public IActionResult RolPaneli()
        {
            ViewBag.Roller = _context.Roller.ToList();
            return View(_context.Kullanicilar.Include(u => u.Rol).OrderBy(u => u.RolId).ThenBy(u => u.KullaniciAdi).ToList());
        }

        [HttpPost]
        public IActionResult RolDegistir(int kullaniciId, int yeniRolId)
        {
            var hedef = _context.Kullanicilar.Include(u => u.Rol).FirstOrDefault(u => u.KullaniciId == kullaniciId);
            var yeniRol = _context.Roller.Find(yeniRolId);
            if (hedef == null || yeniRol == null) return RedirectToAction("RolPaneli");
            if (hedef.Rol?.RolAdi == "Site Kurucusu") return Mesajla("RolPaneli", "Site Kurucusu yetkisi değiştirilemez!", hata: true);
            if (yeniRol.RolAdi == "Site Kurucusu") return Mesajla("RolPaneli", "Sistemde tek bir Site Kurucusu olabilir.", hata: true);
            if (AktifRol == "Yönetici" && hedef.Rol?.RolAdi == "Yönetici")
                return Mesajla("RolPaneli", "Admin başka bir adminin rolünü değiştiremez!", hata: true);

            hedef.RolId = yeniRolId;
            hedef.RolTalepEdildi = false;
            _context.SaveChanges();
            return Mesajla("RolPaneli", $"{hedef.KullaniciAdi} rolü '{yeniRol.RolAdi}' yapıldı!");
        }

        public IActionResult KullaniciSil(int id)
        {
            if (AktifRol != "Site Kurucusu") return Mesajla("RolPaneli", "Hesap silme yetkisi sadece Site Kurucusundadır!", hata: true);
            var hedef = _context.Kullanicilar.Include(u => u.Rol).FirstOrDefault(u => u.KullaniciId == id);
            if (hedef == null) return RedirectToAction("RolPaneli");
            if (hedef.Rol?.RolAdi == "Site Kurucusu") return Mesajla("RolPaneli", "Site Kurucusu hesabı silinemez!", hata: true);

            _context.Kullanicilar.Remove(hedef);
            _context.SaveChanges();
            return Mesajla("RolPaneli", $"{hedef.KullaniciAdi} hesabı silindi.");
        }

        public IActionResult Guncelle(int id)
        {
            var ilan = _context.Ilanlar.Find(id);
            if (ilan == null || ilan.IsDeleted) return NotFound();

            HelperVerileriYukle();
            return View(ilan);
        }

        [HttpPost]
        public IActionResult Guncelle(Ilan ilan, IFormFile? fotoDosyasi)
        {
            var eski = _context.Ilanlar.Find(ilan.IlanId);
            if (eski == null || eski.IsDeleted) return NotFound();

            IlanAlanlariniKopyala(eski, ilan);
            KategoriAlanlariniTemizle(eski);
            eski.FotoYolu = DosyaKaydet(fotoDosyasi, "ilanlar") ?? eski.FotoYolu;

            _context.SaveChanges();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult CopKutusu()
        {
            ViewBag.SilinenBasvurular = BasvuruSorgu(true).OrderByDescending(b => b.DeletedAt).ToList();
            return View(IlanSorgu(true).OrderByDescending(i => i.DeletedAt).ToList());
        }

        public IActionResult BasvuruExcelIndir(string? durumFiltre, string? arama) => File(
            ExcelHelper.BasvuruListesiOlustur(BasvuruFiltrele(BasvuruSorgu(), durumFiltre, arama).OrderByDescending(b => b.BasvuruTarihi).ToList()),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Kayit_Listesi_{DateTime.Now:yyyyMMdd}.xlsx");

        public IActionResult IlanExcelIndir(IlanFiltre f) => File(
            ExcelHelper.IlanListesiOlustur(IlanFiltrele(IlanSorgu().Where(i => i.OnayDurumu == "Onaylandı"), f).ToList()),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Emlak_Ilan_Listesi_{DateTime.Now:yyyyMMdd}.xlsx");

        public IActionResult PdfRapor() => File(
            PdfHelper.RaporOlustur(IlanSorgu().ToList(), BasvuruSorgu().OrderByDescending(b => b.BasvuruTarihi).ToList()),
            "application/pdf",
            $"Emlak_Raporu_{DateTime.Now:yyyyMMdd}.pdf");

        private IActionResult IlanDurumDegistir(int id, bool sil, string action, string? controller, string mesaj)
        {
            var ilan = _context.Ilanlar.Find(id);
            if (ilan == null || ilan.IsDeleted == sil) return NotFound();

            ilan.IsDeleted = sil;
            ilan.DeletedAt = sil ? DateTime.Now : null;
            _context.SaveChanges();
            return Mesajla(action, mesaj, controller);
        }

        private IActionResult BasvuruDurumDegistir(int id, bool sil, string mesaj)
        {
            var b = _context.Basvurular.Find(id);
            if (b == null || b.IsDeleted == sil) return NotFound();

            b.IsDeleted = sil;
            b.DeletedAt = sil ? DateTime.Now : null;
            _context.SaveChanges();
            return Mesajla("GelenBasvurular", mesaj);
        }

        private static void IlanAlanlariniKopyala(Ilan hedef, Ilan kaynak)
        {
            hedef.Baslik = kaynak.Baslik;
            hedef.Fiyat = kaynak.Fiyat;
            hedef.IlanTuru = kaynak.IlanTuru;
            hedef.Durum = kaynak.Durum;
            hedef.Aciklama = kaynak.Aciklama;
            hedef.AdresTarifi = kaynak.AdresTarifi;
            hedef.KategoriId = kaynak.KategoriId;
            hedef.LokasyonId = kaynak.LokasyonId;
            hedef.OdaSayisiId = kaynak.OdaSayisiId;
            hedef.KonutTipiId = kaynak.KonutTipiId;
            hedef.EbeveynBanyosu = kaynak.EbeveynBanyosu;
            hedef.AsansorVarMi = kaynak.AsansorVarMi;
            hedef.BahceliMi = kaynak.BahceliMi;
            hedef.HavuzluMu = kaynak.HavuzluMu;
            hedef.Metrekare = kaynak.Metrekare;
            hedef.ImarDurumuId = kaynak.ImarDurumuId;
        }
    }
}