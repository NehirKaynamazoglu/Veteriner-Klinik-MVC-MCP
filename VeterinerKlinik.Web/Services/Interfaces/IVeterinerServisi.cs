using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IVeterinerServisi
{
    Task<IReadOnlyList<Veteriner>> ListeleAsync(bool aktifler);
    Task<IReadOnlyList<Veteriner>> HizmeteGoreListeleAsync(int hizmetId);
    Task<Veteriner?> GetirAsync(int id);
    Task<Veteriner?> KullaniciyaAitVeterineriGetirAsync(string kullaniciId);
    Task<Veteriner?> YetkiliVeterineriGetirAsync(int veterinerId, string? kullaniciId, bool yoneticiMi);
    Task<IReadOnlyList<UygulamaKullanicisi>> VeterinerHesaplariniListeleAsync(string? mevcutHesapId = null);
    Task<Veteriner> KaydetAsync(Veteriner veteriner);
    Task SilAsync(int id);
    Task<IReadOnlyList<VeterinerMusaitlik>> MusaitlikleriListeleAsync(int veterinerId);
    Task<bool> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik);
    Task<bool> MusaitlikPasifeAlAsync(int musaitlikId, int veterinerId);
}
