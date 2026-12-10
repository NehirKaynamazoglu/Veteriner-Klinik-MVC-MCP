using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IVeterinerHizmetTalepServisi
{
    Task<IReadOnlyList<Hizmet>> TalepEdilebilirHizmetleriListeleAsync(string kullaniciId);
    Task<IReadOnlyList<VeterinerHizmetTalebi>> VeterinerTalepleriniListeleAsync(string kullaniciId);
    Task<IReadOnlyList<VeterinerHizmetTalebi>> BekleyenTalepleriListeleAsync();
    Task<bool> TalepOlusturAsync(string kullaniciId, int hizmetId);
    Task<bool> TalepKarariniVerAsync(int talepId, bool onayla);
}
