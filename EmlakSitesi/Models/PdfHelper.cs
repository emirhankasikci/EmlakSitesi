using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EmlakSitesi.Models
{
    public static class PdfHelper
    {
        public static byte[] RaporOlustur(List<Ilan> ilanlar, List<Basvuru> basvurular)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var onayliIlanlar = ilanlar.Where(i => i.OnayDurumu == "Onaylandı").ToList();
            int onayliBasvuru = basvurular.Count(b => b.Durum == "Onaylandı");
            int bekleyenBasvuru = basvurular.Count(b => b.Durum == "Beklemede");
            int toplamBelge = basvurular.Sum(b => b.Belgeler?.Count ?? 0);

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily(Fonts.Arial));

                    page.Header().BorderBottom(1.5f).BorderColor(Colors.Grey.Darken3).PaddingBottom(8).Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("EMLAK PORTFÖY YÖNETİM SİSTEMİ").FontSize(14).Bold().FontColor(Colors.Grey.Darken4);
                            col.Item().Text("Başvuru, Belge Onay Süreci ve Portföy Durum Raporu").FontSize(10).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(150).AlignRight().Column(col =>
                        {
                            col.Item().AlignRight().Text("Rapor Oluşturma Tarihi").FontSize(8).FontColor(Colors.Grey.Darken1);
                            col.Item().AlignRight().Text($"{DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(10).Bold();
                        });
                    });

                    page.Content().PaddingVertical(12).Column(col =>
                    {
                        col.Spacing(12);

                        col.Item().Background(Colors.Grey.Lighten4).Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Row(row =>
                        {
                            row.RelativeItem().Text($"Yayındaki İlan: {onayliIlanlar.Count}").Bold();
                            row.RelativeItem().Text($"Toplam Başvuru: {basvurular.Count}").Bold();
                            row.RelativeItem().Text($"Onaylı Başvuru: {onayliBasvuru}").Bold().FontColor(Colors.Green.Darken2);
                            row.RelativeItem().Text($"Bekleyen: {bekleyenBasvuru}").Bold().FontColor(Colors.Orange.Darken2);
                            row.RelativeItem().Text($"Yüklenen Belge: {toplamBelge}").Bold().FontColor(Colors.Blue.Darken2);
                        });

                        col.Item().Text("1. BAŞVURU VE BELGE ONAY DURUMU LİSTESİ").FontSize(11).Bold().FontColor(Colors.Grey.Darken4);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Aday Kullanıcı").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Başvurulan İlan").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Başvuru Tarihi").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Admin Onay Durumu").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Belge Durumu").FontColor(Colors.White).Bold();
                            });

                            if (basvurular.Count == 0)
                            {
                                table.Cell().ColumnSpan(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6)
                                    .Text("Kayıtlı başvuru bulunmamaktadır.").Italic();
                            }
                            else
                            {
                                foreach (var b in basvurular)
                                {
                                    int belgeSayi = b.Belgeler?.Count ?? 0;
                                    string belgeMetin = belgeSayi > 0
                                        ? $"{belgeSayi} Belge Yüklendi"
                                        : (b.Durum == "Onaylandı" ? "Yükleme Bekleniyor" : "Yetki Kapalı");

                                    var durumRenk = b.Durum == "Onaylandı" ? Colors.Green.Darken2 :
                                                    b.Durum == "Reddedildi" ? Colors.Red.Darken2 : Colors.Orange.Darken2;

                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(b.KullaniciAdi).Bold();
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(b.Ilan?.Baslik ?? "-");
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"{b.BasvuruTarihi:dd.MM.yyyy HH:mm}");
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(b.Durum).FontColor(durumRenk).Bold();
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(belgeMetin);
                                }
                            }
                        });

                        col.Item().PaddingTop(6).Text("2. YAYINDAKİ AKTİF EMLAK İLANLARI").FontSize(11).Bold().FontColor(Colors.Grey.Darken4);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("İlan Başlığı").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Kategori").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("İl").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Tür / Durum").FontColor(Colors.White).Bold();
                                header.Cell().Background(Colors.Grey.Darken3).Padding(5).Text("Fiyat").FontColor(Colors.White).Bold();
                            });

                            foreach (var i in onayliIlanlar)
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(i.Baslik).Bold();
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(i.Kategori?.KategoriAd ?? "-");
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(i.Lokasyon?.LokasyonAd ?? "-");
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"{i.IlanTuru} / {i.Durum}");
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"{i.Fiyat:N0} TL").Bold();
                            }
                        });
                    });

                    page.Footer().BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(6).AlignCenter().Text(text =>
                    {
                        text.Span("Sayfa ").FontSize(9).FontColor(Colors.Grey.Darken1);
                        text.CurrentPageNumber().FontSize(9).Bold();
                        text.Span(" / ").FontSize(9).FontColor(Colors.Grey.Darken1);
                        text.TotalPages().FontSize(9).Bold();
                    });
                });
            }).GeneratePdf();
        }
    }
}