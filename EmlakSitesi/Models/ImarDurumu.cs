using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmlakSitesi.Models
{
    [Table("ImarDurumlari")]
    public class ImarDurumu
    {
        [Key]
        public int ImarDurumuId { get; set; }
        public string ImarAdi { get; set; }
    }
}