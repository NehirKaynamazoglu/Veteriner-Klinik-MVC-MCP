namespace VeterinerKlinik.Web.Models.Enums;

// Randevunun işlem sürecinde alabileceği durumları belirtir.
public enum RandevuDurumu
{
    Beklemede = 0,
    Onaylandi = 1,
    Tamamlandi = 2,
    IptalEdildi = 3,
    Reddedildi = 4
}
