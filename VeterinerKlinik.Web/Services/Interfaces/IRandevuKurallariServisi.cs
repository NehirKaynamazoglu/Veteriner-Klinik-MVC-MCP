using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRandevuKurallariServisi
{
    Task<bool> SaatMusaitMiAsync(
        int veterinerId,
        DateTime baslangicYerel,
        DateTime bitisYerel,
        int? haricRandevuId = null,
        CancellationToken cancellationToken = default);
    string? DurumGecisiHataMesaji(
        RandevuDurumu mevcut,
        RandevuDurumu yeni,
        DateTime bitisZamaniUtc,
        DateTime simdiUtc);
}
