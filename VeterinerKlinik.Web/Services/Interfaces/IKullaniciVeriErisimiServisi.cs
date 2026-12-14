using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKullaniciVeriErisimiServisi
{
    IQueryable<EvcilHayvan> ErisimliHayvanlar(string? kullaniciId, string rol);
    IQueryable<Randevu> ErisimliRandevular(string? kullaniciId, string rol);
}
