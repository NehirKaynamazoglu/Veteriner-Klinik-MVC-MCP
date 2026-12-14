using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKlinikServisi
{
    Task<IReadOnlyList<Klinik>> ListeleAsync(bool aktifler);
    Task<SayfaliListe<Klinik>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default);
    Task<Klinik?> GetirAsync(int id);
    Task<Klinik> KaydetAsync(Klinik klinik);
    Task SilAsync(int id);
}
