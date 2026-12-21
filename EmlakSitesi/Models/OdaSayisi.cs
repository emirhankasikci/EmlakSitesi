using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmlakSitesi.Models
{
    [Table("OdaSayilari")]
    public class OdaSayisi
    {
        [Key]
        public int OdaSayisiId { get; set; }
        public string OdaAdi { get; set; }
    }
}