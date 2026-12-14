using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IHizmetServisi
{
    Task<IReadOnlyList<Hizmet>> ListeleAsync(bool aktifler);
    Task<SayfaliListe<Hizmet>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default);
    Task<Hizmet?> GetirAsync(int id);
    Task<Hizmet> KaydetAsync(Hizmet hizmet);
    Task SilAsync(int id);
}
