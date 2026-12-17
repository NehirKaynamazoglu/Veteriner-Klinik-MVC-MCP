using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKullaniciVeriErisimiServisi
{
    // Kullanıcı id'si ve rolüne göre sorgulanabilecek hayvanları verir.
    IQueryable<EvcilHayvan> ErisimliHayvanlar(string? kullaniciId, string rol);
    // Kullanıcı id'si ve rolüne göre sorgulanabilecek randevuları verir.
    IQueryable<Randevu> ErisimliRandevular(string? kullaniciId, string rol);
}
