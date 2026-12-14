using Microsoft.AspNetCore.Http;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IEvcilHayvanServisi
{
    Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(string? kullaniciId, string rol);
    Task<SayfaliListe<EvcilHayvan>> HayvanlariSayfalaAsync(
        string? kullaniciId, string rol, string? arama, int sayfa, CancellationToken cancellationToken = default);
    Task<EvcilHayvan?> HayvanGetirAsync(int id, string? kullaniciId, string rol);
    Task<bool> HayvanKaydetAsync(
        EvcilHayvan hayvan, IFormFile? foto, string? kullaniciId, string rol);
    Task SilAsync(int id, string? kullaniciId, string rol);
    Task<SayfaliListe<AsiKaydi>> AsilariSayfalaAsync(
        string? kullaniciId,
        string rol,
        int? evcilHayvanId,
        string? arama,
        int sayfa,
        CancellationToken cancellationToken = default);
    Task<AsiKaydi?> AsiGetirAsync(int id, string? kullaniciId, string rol);
    Task<bool> AsiKaydetAsync(AsiKaydi asi, string? kullaniciId, string rol);
    Task<bool> AsiSilAsync(int id, string? kullaniciId, string rol);
    Task<IReadOnlyList<UygulamaKullanicisi>> UyeHesaplariniListeleAsync();
    Task<IReadOnlyList<Veteriner>> AsiVeterinerleriniListeleAsync(string? kullaniciId, string rol);
}
