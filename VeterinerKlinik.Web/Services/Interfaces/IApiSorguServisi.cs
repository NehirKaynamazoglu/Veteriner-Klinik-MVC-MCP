using VeterinerKlinik.Web.Models.ApiDtos;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IApiSorguServisi
{
    Task<IReadOnlyList<VeterinerApiDto>> VeterinerleriGetirAsync(
        string? uzmanlik, int? hizmetId, bool? aktifMi, CancellationToken cancellationToken);

    Task<IReadOnlyList<VeterinerUygunlukApiDto>?> UygunluguGetirAsync(
        int hizmetId, DateOnly tarih, CancellationToken cancellationToken);

    Task<string?> HayvanSahibiniGetirAsync(
        int evcilHayvanId, string? kullaniciId, string rol, CancellationToken cancellationToken);

    Task<EvcilHayvanAsiApiDto?> AsiGecmisiniGetirAsync(
        int evcilHayvanId, string? kullaniciId, string rol, CancellationToken cancellationToken);

    Task<IReadOnlyList<HizmetCiroApiDto>> HizmetCiroRaporuGetirAsync(
        string? kullaniciId, string rol, CancellationToken cancellationToken);

    Task<IReadOnlyList<RandevuApiDto>> RandevulariGetirAsync(
        string? kullaniciId, string rol, CancellationToken cancellationToken);

    Task<RandevuApiDto?> RandevuGetirAsync(
        int id, string? kullaniciId, string rol, CancellationToken cancellationToken);
}
