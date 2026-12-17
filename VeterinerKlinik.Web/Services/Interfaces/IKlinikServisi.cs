using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKlinikServisi
{
    // Aktiflik tercihine göre klinikleri listeler.
    Task<IReadOnlyList<Klinik>> ListeleAsync(bool aktifler);
    // Arama ve sayfa bilgisine göre klinikleri döndürür.
    Task<SayfaliListe<Klinik>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default);
    // Id ile kliniği bulur.
    Task<Klinik?> GetirAsync(int id);
    // Kliniği ekler veya günceller.
    Task<Klinik> KaydetAsync(Klinik klinik);
    // Id ile kliniği siler; bağlı veteriner varsa işlem başarısız olur.
    Task SilAsync(int id);
}
