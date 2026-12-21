using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmlakSitesi.Models;

namespace EmlakSitesi.Controllers
{
    public class HomeController : BaseController
    {
        private static readonly string[] IzinliUzantilar = { ".pdf", ".docx", ".xlsx", ".jpg", ".png" };
        private const long MaxBoyut = 5 * 1024 * 1024;

        public HomeController(AppDbContext context, IWebHostEnvironment env) : base(context, env) { }

        public IActionResult Giris(string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public IActionResult Giris(string KullaniciAdi, string Sifre, string? returnUrl)
        {
            var user = _context.Kullanicilar.Include(k => k.Rol)
                .FirstOrDefault(u => u.KullaniciAdi == KullaniciAdi && u.Sifre == Sifre);

            if (user == null)
            {
                ViewBag.Hata = "Kullanıcı adı veya şifre hatalı!";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            OturumAc(user.KullaniciId, user.KullaniciAdi, user.Rol?.RolAdi ?? "Üye");
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl) : RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult KayitOl(string KullaniciAdi, string Sifre, string SifreTekrar, string? returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            var ad = KullaniciAdi?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(Sifre))
                return KayitHatasi("Kullanıcı adı ve şifre boş bırakılamaz!");
            if (Sifre != SifreTekrar)
                return KayitHatasi("Girdiğiniz şifreler birbiriyle uyuşmuyor!");
            if (_context.Kullanicilar.Any(u => u.KullaniciAdi.ToLower() == ad.ToLower()))
                return KayitHatasi("Bu kullanıcı adı zaten alınmış, farklı bir ad deneyin!");

            var uyeRolu = _context.Roller.FirstOrDefault(r => r.RolAdi == "Üye" || r.RolAdi == "Uye");
            var yeni = new Kullanici { KullaniciAdi = ad, Sifre = Sifre, RolId = uyeRolu?.RolId ?? 3 };
            _context.Kullanicilar.Add(yeni);
            _context.SaveChanges();

            OturumAc(yeni.KullaniciId, yeni.KullaniciAdi, uyeRolu?.RolAdi ?? "Üye");
            TempData["Mesaj"] = $"Hoş geldin {yeni.KullaniciAdi}! Hesabın oluşturuldu.";
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl) : RedirectToAction("Index");
        }

        public IActionResult Cikis()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }

        public IActionResult Index(IlanFiltre f)
        {
            var ilanlar = IlanFiltrele(IlanSorgu().Where(i => i.OnayDurumu == "Onaylandı"), f).ToList();

            HelperVerileriYukle();
            ViewBag.SeciliKategori = f.KategoriId;
            ViewBag.SeciliLokasyon = f.LokasyonId;
            ViewBag.SeciliTur = f.IlanTuru;
            ViewBag.SeciliOda = f.OdaSayisiId;
            ViewBag.SeciliKonutTipi = f.KonutTipiId;
            ViewBag.SeciliEbeveyn = f.EbeveynBanyosu;
            ViewBag.SeciliBahceli = f.BahceliMi;
            ViewBag.MinMetrekare = f.MinMetrekare;
            ViewBag.MaxMetrekare = f.MaxMetrekare;
            ViewBag.SeciliImar = f.ImarDurumuId;

            ViewBag.AktifIlanSayisi = _context.Ilanlar.Count(i => !i.IsDeleted && i.OnayDurumu == "Onaylandı" && i.Durum == "Aktif");
            ViewBag.OnayliBasvuruSayisi = _context.Basvurular.Count(b => !b.IsDeleted && b.Durum == "Onaylandı");

            if (AktifKullaniciAdi != null)
            {
                if (YonetimYetkisiVarMi)
                {
                    ViewBag.BekleyenIlanSayisi = _context.Ilanlar.Count(i => !i.IsDeleted && i.OnayDurumu == "Onay Bekliyor");
                    ViewBag.BekleyenBasvuruSayisi = _context.Basvurular.Count(b => !b.IsDeleted && b.Durum == "Beklemede");
                    ViewBag.BekleyenTalepSayisi = _context.Kullanicilar.Count(u => u.RolTalepEdildi);
                    ViewBag.IlanBildirimGizli = HttpContext.Session.GetString("IlanBildirimGizli") == "1";
                    ViewBag.BasvuruBildirimGizli = HttpContext.Session.GetString("BasvuruBildirimGizli") == "1";
                    ViewBag.TalepBildirimGizli = HttpContext.Session.GetString("TalepBildirimGizli") == "1";
                }
                else
                {
                    ViewBag.BenimIlanTaleplerim = IlanSorgu().Where(i => i.EkleyenKullanici == AktifKullaniciAdi).OrderByDescending(i => i.IlanId).ToList();
                    ViewBag.BenimBasvurularim = BasvuruSorgu().Where(b => b.KullaniciAdi == AktifKullaniciAdi).OrderByDescending(b => b.BasvuruTarihi).ToList();
                }
            }

            return View(ilanlar);
        }

        [GirisGerekli]
        public IActionResult Ekle()
        {
            HelperVerileriYukle();
            return View();
        }

        [HttpPost, GirisGerekli]
        public IActionResult Ekle(Ilan ilan, IFormFile? fotoDosyasi)
        {
            if (!YonetimYetkisiVarMi && (fotoDosyasi == null || fotoDosyasi.Length == 0))
            {
                ViewBag.Hata = "İlan oluşturmak için fotoğraf yüklemeniz zorunludur!";
                HelperVerileriYukle();
                return View(ilan);
            }

            KategoriAlanlariniTemizle(ilan);
            ilan.FotoYolu = DosyaKaydet(fotoDosyasi, "ilanlar");
            ilan.EkleyenKullanici = AktifKullaniciAdi;
            ilan.IsOnayli = YonetimYetkisiVarMi;
            ilan.OnayDurumu = YonetimYetkisiVarMi ? "Onaylandı" : "Onay Bekliyor";

            if (!YonetimYetkisiVarMi) HttpContext.Session.Remove("IlanBildirimGizli");

            _context.Ilanlar.Add(ilan);
            _context.SaveChanges();
            return Mesajla("Index", YonetimYetkisiVarMi
                ? "İlanınız doğrudan yayına alındı!"
                : "İlan talebiniz yönetici onayına gönderildi!");
        }

        [GirisGerekli]
        public IActionResult KullaniciIlanSil(int id)
        {
            var ilan = _context.Ilanlar.FirstOrDefault(i => i.IlanId == id && i.EkleyenKullanici == AktifKullaniciAdi && !i.IsDeleted);
            if (ilan == null) return NotFound();

            ilan.IsDeleted = true;
            ilan.DeletedAt = DateTime.Now;
            _context.SaveChanges();
            return Mesajla("Index", "İlan kaydınız çöp kutusuna taşındı.");
        }

        [GirisGerekli]
        public IActionResult Basvur(int id)
        {
            if (YonetimYetkisiVarMi) return Mesajla("Index", "Yönetici hesapları ilanlara başvuru yapamaz.", hata: true);

            var ilan = _context.Ilanlar.Find(id);
            if (ilan == null || ilan.IsDeleted) return NotFound();
            if (ilan.OnayDurumu != "Onaylandı" || ilan.Durum != "Aktif") return Mesajla("Index", "Bu ilan aktif değil.", hata: true);
            if (ilan.EkleyenKullanici == AktifKullaniciAdi) return Mesajla("Index", "Kendi ilanınıza başvuramazsınız.", hata: true);
            if (_context.Basvurular.Any(b => b.IlanId == id && b.KullaniciAdi == AktifKullaniciAdi && !b.IsDeleted))
                return Mesajla("Index", "Bu ilana zaten başvurunuz bulunuyor!", hata: true);

            _context.Basvurular.Add(new Basvuru { IlanId = id, KullaniciAdi = AktifKullaniciAdi!, BasvuruTarihi = DateTime.Now });
            _context.SaveChanges();
            HttpContext.Session.Remove("BasvuruBildirimGizli");
            return Mesajla("Index", $"'{ilan.Baslik}' ilanına başvurunuz oluşturuldu.");
        }

        [HttpPost, GirisGerekli]
        public IActionResult BelgeYukle(int basvuruId, IFormFile? belgeDosyasi)
        {
            var basvuru = _context.Basvurular.FirstOrDefault(b => b.BasvuruId == basvuruId && b.KullaniciAdi == AktifKullaniciAdi && !b.IsDeleted);
            if (basvuru?.Durum != "Onaylandı") return Mesajla("Index", "Belge yükleme yetkiniz kapalı!", hata: true);
            if (belgeDosyasi == null || belgeDosyasi.Length == 0) return Mesajla("Index", "Lütfen bir dosya seçin.", hata: true);
            if (belgeDosyasi.Length > MaxBoyut) return Mesajla("Index", "Dosya boyutu maksimum 5 MB olabilir!", hata: true);
            if (!IzinliUzantilar.Contains(Path.GetExtension(belgeDosyasi.FileName).ToLowerInvariant()))
                return Mesajla("Index", "Sadece .pdf, .docx, .xlsx, .jpg ve .png yükleyebilirsiniz.", hata: true);

            var dosyaYolu = DosyaKaydet(belgeDosyasi, "Uploads", "Documents");
            if (dosyaYolu == null) return Mesajla("Index", "Dosya kaydedilemedi.", hata: true);

            var orijinalAd = Path.GetFileName(belgeDosyasi.FileName);
            _context.BasvuruBelgeleri.Add(new BasvuruBelge
            {
                BasvuruId = basvuru.BasvuruId,
                OrijinalDosyaAdi = orijinalAd,
                DosyaYolu = dosyaYolu,
                YukleyenKullanici = AktifKullaniciAdi!,
                YuklenmeTarihi = DateTime.Now
            });
            _context.SaveChanges();
            return Mesajla("Index", $"'{orijinalAd}' belgesi başarıyla yüklendi!");
        }

        [GirisGerekli]
        public IActionResult Profil()
        {
            var user = _context.Kullanicilar.Include(u => u.Rol).FirstOrDefault(u => u.KullaniciAdi == AktifKullaniciAdi);
            if (user == null) return RedirectToAction("Giris");

            ViewBag.BasvuruSayim = _context.Basvurular.Count(b => b.KullaniciAdi == AktifKullaniciAdi && !b.IsDeleted);
            return View(user);
        }

        [HttpPost, GirisGerekli]
        public IActionResult SifreDegistir(string eskiSifre, string yeniSifre, string yeniSifreTekrar)
        {
            var user = _context.Kullanicilar.FirstOrDefault(u => u.KullaniciAdi == AktifKullaniciAdi);
            if (user == null) return RedirectToAction("Giris");
            if (user.Sifre != eskiSifre) return Mesajla("Profil", "Mevcut şifrenizi hatalı girdiniz!", hata: true);
            if (string.IsNullOrWhiteSpace(yeniSifre) || yeniSifre != yeniSifreTekrar)
                return Mesajla("Profil", "Yeni şifreler uyuşmuyor veya boş!", hata: true);

            user.Sifre = yeniSifre;
            _context.SaveChanges();
            return Mesajla("Profil", "Şifreniz başarıyla güncellendi!");
        }

        [GirisGerekli]
        public IActionResult YetkiTalepEt()
        {
            var user = _context.Kullanicilar.FirstOrDefault(u => u.KullaniciAdi == AktifKullaniciAdi);
            if (user != null && !user.RolTalepEdildi)
            {
                user.RolTalepEdildi = true;
                _context.SaveChanges();
                HttpContext.Session.Remove("TalepBildirimGizli");
                return Mesajla("Profil", "Yönetici yetki talebiniz iletildi!");
            }
            return RedirectToAction("Profil");
        }

        private void OturumAc(int id, string ad, string rol)
        {
            HttpContext.Session.SetInt32("KullaniciId", id);
            HttpContext.Session.SetString("KullaniciAdi", ad);
            HttpContext.Session.SetString("Rol", rol);
        }

        private IActionResult KayitHatasi(string mesaj)
        {
            ViewBag.KayitHata = mesaj;
            ViewBag.AktifSekme = "kayit";
            return View("Giris");
        }
    }
}