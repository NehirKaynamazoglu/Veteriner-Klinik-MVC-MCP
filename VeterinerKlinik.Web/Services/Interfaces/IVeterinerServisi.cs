using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IVeterinerServisi
{
    // Aktiflik tercihine göre veterinerleri listeler.
    Task<IReadOnlyList<Veteriner>> ListeleAsync(bool aktifler);
    // Arama ve sayfa parametreleriyle veterinerleri sayfalı getirir.
    Task<SayfaliListe<Veteriner>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default);
    // Seçilen hizmeti sunan aktif veterinerleri listeler.
    Task<IReadOnlyList<Veteriner>> HizmeteGoreListeleAsync(int hizmetId, string? kullaniciId = null);
    // Id ile veteriner profilini bulur.
    Task<Veteriner?> GetirAsync(int id);
    // Yönetici veya ilgili veteriner hesabının erişebildiği profili bulur.
    Task<Veteriner?> YetkiliVeterineriGetirAsync(int veterinerId, string? kullaniciId, bool yoneticiMi);
    // Formda seçilebilecek ve başka profile bağlanmamış veteriner hesaplarını listeler.
    Task<IReadOnlyList<UygulamaKullanicisi>> VeterinerHesaplariniListeleAsync(string? mevcutHesapId = null);
    // Veteriner profilini ekler ya da günceller.
    Task<Veteriner> KaydetAsync(Veteriner veteriner);
    // Id ile veteriner profilini siler.
    Task SilAsync(int id);
    // Veterinerin aktif çalışma saatlerini listeler.
    Task<IReadOnlyList<VeterinerMusaitlik>> MusaitlikleriListeleAsync(int veterinerId);
    // Yeni çalışma saati aralığını kontrol edip kaydeder; uygun değilse false döner.
    Task<bool> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik);
    // Veterinere ait müsaitlik kaydını pasif yapar.
    Task<bool> MusaitlikPasifeAlAsync(int musaitlikId, int veterinerId);
}
