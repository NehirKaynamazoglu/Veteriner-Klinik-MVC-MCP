using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IHizmetServisi
{
    // Aktiflik tercihine göre hizmetleri listeler.
    Task<IReadOnlyList<Hizmet>> ListeleAsync(bool aktifler);
    // Arama metni ve sayfaya göre hizmetleri getirir.
    Task<SayfaliListe<Hizmet>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default);
    // Id ile bir hizmeti bulur.
    Task<Hizmet?> GetirAsync(int id);
    // Hizmeti ekler veya günceller ve kayıtlı halini döndürür.
    Task<Hizmet> KaydetAsync(Hizmet hizmet);
    // Id ile hizmeti siler; bağlı kayıtlar varsa hata verebilir.
    Task SilAsync(int id);
}
