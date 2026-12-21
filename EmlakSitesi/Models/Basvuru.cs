using System;
using System.Collections.Generic;

namespace EmlakSitesi.Models
{
    public class Basvuru
    {
        public int BasvuruId { get; set; }
        public int IlanId { get; set; }
        public virtual Ilan? Ilan { get; set; }
        public string KullaniciAdi { get; set; } = string.Empty;
        public string? BelgeYolu { get; set; }
        public string Durum { get; set; } = "Beklemede";
        public string? RedAciklamasi { get; set; }
        public DateTime BasvuruTarihi { get; set; } = DateTime.Now;

        public virtual ICollection<BasvuruBelge> Belgeler { get; set; } = new List<BasvuruBelge>();

        // Soft Delete Alanları
        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }
    }
}