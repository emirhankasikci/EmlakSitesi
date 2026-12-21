using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmlakSitesi.Models
{
    [Table("BasvuruBelgeleri")]
    public class BasvuruBelge
    {
        [Key]
        public int BelgeId { get; set; }
        public int BasvuruId { get; set; }

        [ForeignKey("BasvuruId")]
        public virtual Basvuru? Basvuru { get; set; }

        public string OrijinalDosyaAdi { get; set; }
        public string DosyaYolu { get; set; }
        public string YukleyenKullanici { get; set; }
        public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;
    }
}