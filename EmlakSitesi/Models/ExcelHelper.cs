using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;

namespace EmlakSitesi.Models
{
    public static class ExcelHelper
    {
        public static byte[] BasvuruListesiOlustur(List<Basvuru> basvurular)
        {
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Basvuru_Listesi");

            string[] basliklar =
            {
                "Başvuru No",
                "Başvuru Tarihi",
                "Aday Kullanıcı",
                "İlan Başlığı",
                "İl",
                "Admin Onay Durumu",
                "Yüklenen Belge Sayısı",
                "Red Açıklaması"
            };
            BaslikSatiriHazirla(ws, basliklar);

            int satir = 2;
            foreach (var b in basvurular)
            {
                ws.Cell(satir, 1).Value = b.BasvuruId;
                ws.Cell(satir, 2).Value = b.BasvuruTarihi.ToString("dd.MM.yyyy HH:mm");
                ws.Cell(satir, 3).Value = b.KullaniciAdi;
                ws.Cell(satir, 4).Value = b.Ilan?.Baslik ?? "-";
                ws.Cell(satir, 5).Value = b.Ilan?.Lokasyon?.LokasyonAd ?? "-";
                ws.Cell(satir, 6).Value = b.Durum;
                ws.Cell(satir, 7).Value = b.Belgeler?.Count ?? 0;
                ws.Cell(satir, 8).Value = b.RedAciklamasi ?? "-";
                satir++;
            }

            return ByteOlarakKaydet(workbook, ws);
        }

        public static byte[] IlanListesiOlustur(List<Ilan> ilanlar)
        {
            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Emlak_Ilanlari");

            string[] basliklar =
            {
                "İlan No",
                "İlan Başlığı",
                "Kategori",
                "Teknik Özellikler",
                "İl",
                "Tür",
                "Fiyat (TL)"
            };
            BaslikSatiriHazirla(ws, basliklar);

            int satir = 2;
            foreach (var i in ilanlar)
            {
                ws.Cell(satir, 1).Value = i.IlanId;
                ws.Cell(satir, 2).Value = i.Baslik;
                ws.Cell(satir, 3).Value = i.Kategori?.KategoriAd ?? "-";
                ws.Cell(satir, 4).Value = IlanDetayMetniOlustur(i);
                ws.Cell(satir, 5).Value = i.Lokasyon?.LokasyonAd ?? "-";
                ws.Cell(satir, 6).Value = i.IlanTuru;
                ws.Cell(satir, 7).Value = i.Fiyat;
                satir++;
            }

            return ByteOlarakKaydet(workbook, ws);
        }

        private static string IlanDetayMetniOlustur(Ilan i)
        {
            if (i.Kategori?.KategoriAd != "Konut")
                return $"{i.Metrekare ?? 0} m² | {i.ImarDurumu?.ImarAdi ?? "-"}";

            var parcalar = new List<string>
            {
                i.OdaSayisi?.OdaAdi ?? "-",
                i.KonutTipi?.TipAdi ?? "-"
            };

            if (i.EbeveynBanyosu) parcalar.Add("Ebeveyn Banyolu");
            if (i.AsansorVarMi) parcalar.Add("Asansörlü");
            if (i.BahceliMi) parcalar.Add("Bahçeli");
            if (i.HavuzluMu) parcalar.Add("Havuzlu");

            return string.Join(" | ", parcalar);
        }

        private static void BaslikSatiriHazirla(IXLWorksheet ws, string[] basliklar)
        {
            for (int c = 0; c < basliklar.Length; c++)
                ws.Cell(1, c + 1).Value = basliklar[c];

            var baslikAlani = ws.Range(1, 1, 1, basliklar.Length);
            baslikAlani.Style.Font.Bold = true;
            baslikAlani.Style.Font.FontColor = XLColor.White;
            baslikAlani.Style.Fill.BackgroundColor = XLColor.FromHtml("#212529");
        }

        private static byte[] ByteOlarakKaydet(XLWorkbook workbook, IXLWorksheet ws)
        {
            ws.Columns().AdjustToContents();
            using var ms = new MemoryStream();
            workbook.SaveAs(ms);
            return ms.ToArray();
        }
    }
}