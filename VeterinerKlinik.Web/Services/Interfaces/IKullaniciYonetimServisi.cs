using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKullaniciYonetimServisi
{
    Task<SayfaliListe<KullaniciYonetimKaydi>> SayfaliListeleAsync(
        string? arama, int sayfa, CancellationToken cancellationToken = default);
    Task<KullaniciYonetimKaydi?> GetirAsync(string id);
    Task OlusturAsync(
        string ad,
        string soyad,
        string eposta,
        string? telefon,
        string rol,
        string geciciParola,
        int? klinikId,
        string? uzmanlikAlani);
    Task KaydetAsync(
        string id,
        string ad,
        string soyad,
        string eposta,
        string? telefon,
        string rol,
        int? klinikId,
        string? uzmanlikAlani);
    Task SilAsync(string id, string aktifKullaniciId);
}
