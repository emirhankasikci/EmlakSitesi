using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmlakSitesi.Models
{
    [Table("KonutTipleri")]
    public class KonutTipi
    {
        [Key]
        public int KonutTipiId { get; set; }
        public string TipAdi { get; set; }
    }
}