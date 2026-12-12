using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRandevuServisi
{
    Task GecmisOnayliRandevulariTamamlaAsync();
    Task<IReadOnlyList<Randevu>> ListeleAsync(string kullaniciId, string rol);
    Task<Randevu?> GetirAsync(int id, string kullaniciId, string rol);
    Task<bool> OlusturAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        bool yoneticiMi,
        CancellationToken cancellationToken = default);
    Task<Randevu?> OlusturApiAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string uyeId,
        CancellationToken cancellationToken = default);
    Task<bool> DurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        string rol,
        string? muayeneNotu = null);
    Task<bool> MuayeneNotuGuncelleAsync(
        int randevuId,
        string? muayeneNotu,
        string kullaniciId,
        string rol);
    Task SilAsync(int id);
}
