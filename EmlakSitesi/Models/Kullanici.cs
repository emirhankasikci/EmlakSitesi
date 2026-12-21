namespace EmlakSitesi.Models
{
    public class Kullanici
    {
        public int KullaniciId { get; set; }
        public string KullaniciAdi { get; set; }
        public string Sifre { get; set; }
        public bool RolTalepEdildi { get; set; }

        public int RolId { get; set; }
        public virtual Rol? Rol { get; set; }
    }
}