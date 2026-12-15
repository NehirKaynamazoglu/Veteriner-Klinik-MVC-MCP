using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRandevuServisi
{
    Task GecmisOnayliRandevulariTamamlaAsync(CancellationToken cancellationToken = default);
    Task<SayfaliListe<Randevu>> SayfaliListeleAsync(
        string kullaniciId, string rol, string? arama, int sayfa, CancellationToken cancellationToken = default);
    Task<Randevu?> GetirAsync(
        int id, string kullaniciId, string rol, CancellationToken cancellationToken = default);
    Task<bool> OlusturAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        string rol,
        CancellationToken cancellationToken = default);
    Task<Randevu?> OlusturApiAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        string rol,
        string? uyeId,
        CancellationToken cancellationToken = default);
    Task<RandevuDurumGuncellemeSonucu> DurumGuncelleAsync(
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

public sealed record RandevuDurumGuncellemeSonucu(bool Basarili, string Mesaj);
