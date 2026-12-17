using VeterinerKlinik.Web.Models.ApiDtos;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IApiSorguServisi
{
    // Filtreleri alır ve eşleşen veterinerleri API veri biçiminde döndürür.
    Task<IReadOnlyList<VeterinerApiDto>> VeterinerleriGetirAsync(
        string? uzmanlik, int? hizmetId, bool? aktifMi, CancellationToken cancellationToken);

    // Hizmet ve tarihi alır; uygun saat listesi veya hizmet yoksa null döndürür.
    Task<IReadOnlyList<VeterinerUygunlukApiDto>?> UygunluguGetirAsync(
        int hizmetId, DateOnly tarih, CancellationToken cancellationToken);

    // Yetki kapsamındaki hayvanın sahibinin kullanıcı id'sini bulur.
    Task<string?> HayvanSahibiniGetirAsync(
        int evcilHayvanId, string? kullaniciId, string rol, CancellationToken cancellationToken);

    // Hayvanın aşı geçmişiyle yaklaşan/geciken dozları getirir; kayıt erişilemiyorsa null verir.
    Task<EvcilHayvanAsiApiDto?> AsiGecmisiniGetirAsync(
        int evcilHayvanId, string? kullaniciId, string rol, CancellationToken cancellationToken);

    // Erişilebilir randevuları hizmete göre gruplayarak gelir raporu döndürür.
    Task<IReadOnlyList<HizmetCiroApiDto>> HizmetCiroRaporuGetirAsync(
        string? kullaniciId, string rol, CancellationToken cancellationToken);

    // Belirtilen kullanıcı ve rolün görebildiği randevuları listeler.
    Task<IReadOnlyList<RandevuApiDto>> RandevulariGetirAsync(
        string? kullaniciId, string rol, CancellationToken cancellationToken);

    // Id ile erişilebilir bir randevuyu bulur; yoksa null döndürür.
    Task<RandevuApiDto?> RandevuGetirAsync(
        int id, string? kullaniciId, string rol, CancellationToken cancellationToken);
}
