using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmlakSitesi.Models
{
    public class Ilan
    {
        [Key]
        public int IlanId { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public decimal Fiyat { get; set; }
        public string IlanTuru { get; set; } = string.Empty;
        public string Durum { get; set; } = "Aktif";
        public string? Aciklama { get; set; }
        public string? AdresTarifi { get; set; }
        public bool IsOnayli { get; set; } = true;

        public int KategoriId { get; set; }
        public virtual Kategori? Kategori { get; set; }

        public int LokasyonId { get; set; }
        public virtual Lokasyon? Lokasyon { get; set; }

        public string? EkleyenKullanici { get; set; }
        public string? FotoYolu { get; set; }
        public string OnayDurumu { get; set; } = "Onaylandı";
        public string? RedAciklamasi { get; set; }

        public int? OdaSayisiId { get; set; }
        [ForeignKey("OdaSayisiId")]
        public virtual OdaSayisi? OdaSayisi { get; set; }

        public int? KonutTipiId { get; set; }
        [ForeignKey("KonutTipiId")]
        public virtual KonutTipi? KonutTipi { get; set; }

        public bool EbeveynBanyosu { get; set; }
        public bool AsansorVarMi { get; set; }
        public bool BahceliMi { get; set; }
        public bool HavuzluMu { get; set; }

        public int? Metrekare { get; set; }

        public int? ImarDurumuId { get; set; }
        [ForeignKey("ImarDurumuId")]
        public virtual ImarDurumu? ImarDurumu { get; set; }

        // Soft Delete Alanları
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }
    }
}