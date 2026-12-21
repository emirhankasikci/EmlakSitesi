using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using EmlakSitesi.Models;

namespace EmlakSitesi.Controllers
{
    public class GirisGerekliAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var s = context.HttpContext.Session;
            if (s.GetString("KullaniciAdi") != null && s.GetString("Rol") != null) return;

            var req = context.HttpContext.Request;
            var returnUrl = req.Method == "GET" ? req.Path + req.QueryString : null;
            context.Result = new RedirectToActionResult("Giris", "Home", new { returnUrl });
        }
    }

    public class YonetimGerekliAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var rol = context.HttpContext.Session.GetString("Rol");
            if (rol != "Yönetici" && rol != "Site Kurucusu")
                context.Result = new RedirectToActionResult("Index", "Home", null);
        }
    }

    public class IlanFiltre
    {
        public int? KategoriId { get; set; }
        public int? LokasyonId { get; set; }
        public string? IlanTuru { get; set; }
        public int? OdaSayisiId { get; set; }
        public int? KonutTipiId { get; set; }
        public bool? EbeveynBanyosu { get; set; }
        public bool? BahceliMi { get; set; }
        public int? MinMetrekare { get; set; }
        public int? MaxMetrekare { get; set; }
        public int? ImarDurumuId { get; set; }
    }

    public abstract class BaseController : Controller
    {
        protected readonly AppDbContext _context;
        protected readonly IWebHostEnvironment _env;

        protected BaseController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        protected string? AktifKullaniciAdi => HttpContext.Session.GetString("KullaniciAdi");
        protected string? AktifRol => HttpContext.Session.GetString("Rol");
        protected bool YonetimYetkisiVarMi => AktifRol == "Yönetici" || AktifRol == "Site Kurucusu";

        protected IActionResult Mesajla(string action, string mesaj, string? controller = null, bool hata = false)
        {
            TempData[hata ? "Hata" : "Mesaj"] = mesaj;
            return controller == null ? RedirectToAction(action) : RedirectToAction(action, controller);
        }

        protected void HelperVerileriYukle()
        {
            ViewBag.Kategoriler = _context.Kategoriler.ToList();
            ViewBag.Lokasyonlar = _context.Lokasyonlar.ToList();
            ViewBag.OdaSayilari = _context.OdaSayilari.ToList();
            ViewBag.KonutTipleri = _context.KonutTipleri.ToList();
            ViewBag.ImarDurumlari = _context.ImarDurumlari.ToList();
        }

        protected IQueryable<Ilan> IlanSorgu(bool silinenler = false) => _context.Ilanlar
            .Include(i => i.Kategori)
            .Include(i => i.Lokasyon)
            .Include(i => i.OdaSayisi)
            .Include(i => i.KonutTipi)
            .Include(i => i.ImarDurumu)
            .Where(i => i.IsDeleted == silinenler);

        protected IQueryable<Basvuru> BasvuruSorgu(bool silinenler = false) => _context.Basvurular
            .Include(b => b.Ilan).ThenInclude(i => i!.Lokasyon)
            .Include(b => b.Belgeler)
            .Where(b => b.IsDeleted == silinenler);

        protected static IQueryable<Ilan> IlanFiltrele(IQueryable<Ilan> q, IlanFiltre f)
        {
            if (f.KategoriId > 0) q = q.Where(i => i.KategoriId == f.KategoriId.Value);
            if (f.LokasyonId > 0) q = q.Where(i => i.LokasyonId == f.LokasyonId.Value);
            if (!string.IsNullOrEmpty(f.IlanTuru)) q = q.Where(i => i.IlanTuru == f.IlanTuru);
            if (f.OdaSayisiId > 0) q = q.Where(i => i.OdaSayisiId == f.OdaSayisiId.Value);
            if (f.KonutTipiId > 0) q = q.Where(i => i.KonutTipiId == f.KonutTipiId.Value);
            if (f.EbeveynBanyosu == true) q = q.Where(i => i.EbeveynBanyosu);
            if (f.BahceliMi == true) q = q.Where(i => i.BahceliMi);
            if (f.MinMetrekare.HasValue) q = q.Where(i => i.Metrekare >= f.MinMetrekare.Value);
            if (f.MaxMetrekare.HasValue) q = q.Where(i => i.Metrekare <= f.MaxMetrekare.Value);
            if (f.ImarDurumuId > 0) q = q.Where(i => i.ImarDurumuId == f.ImarDurumuId.Value);
            return q;
        }

        protected static IQueryable<Basvuru> BasvuruFiltrele(IQueryable<Basvuru> q, string? durum, string? arama)
        {
            if (!string.IsNullOrEmpty(durum)) q = q.Where(b => b.Durum == durum);
            if (!string.IsNullOrWhiteSpace(arama))
            {
                var aranan = arama.Trim().ToLower();
                q = q.Where(b => b.KullaniciAdi.ToLower().Contains(aranan) ||
                                 (b.Ilan != null && b.Ilan.Baslik.ToLower().Contains(aranan)));
            }
            return q;
        }

        protected void KategoriAlanlariniTemizle(Ilan ilan)
        {
            if (_context.Kategoriler.Find(ilan.KategoriId)?.KategoriAd != "Konut")
            {
                ilan.OdaSayisiId = ilan.KonutTipiId = null;
                ilan.EbeveynBanyosu = ilan.AsansorVarMi = ilan.BahceliMi = ilan.HavuzluMu = false;
                return;
            }

            ilan.Metrekare = ilan.ImarDurumuId = null;
            var apartmanMi = ilan.KonutTipiId.HasValue &&
                             _context.KonutTipleri.Find(ilan.KonutTipiId.Value)?.TipAdi.Contains("Apartman") == true;

            if (apartmanMi) ilan.BahceliMi = ilan.HavuzluMu = false;
            else ilan.EbeveynBanyosu = ilan.AsansorVarMi = false;
        }

        protected string? DosyaKaydet(IFormFile? dosya, params string[] klasorler)
        {
            if (dosya == null || dosya.Length == 0) return null;

            var klasor = Path.Combine(new[] { _env.WebRootPath }.Concat(klasorler).ToArray());
            Directory.CreateDirectory(klasor);

            var ad = $"{Guid.NewGuid()}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
            using var stream = new FileStream(Path.Combine(klasor, ad), FileMode.Create);
            dosya.CopyTo(stream);
            return ad;
        }

        protected static string RedSebebiOlustur(string? secenek, string? aciklama)
        {
            var ek = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();
            if (secenek == "Diğer") return ek ?? "Diğer";
            if (!string.IsNullOrWhiteSpace(secenek)) return ek != null ? $"{secenek} ({ek})" : secenek;
            return ek ?? "Belirtilmedi";
        }
    }
}