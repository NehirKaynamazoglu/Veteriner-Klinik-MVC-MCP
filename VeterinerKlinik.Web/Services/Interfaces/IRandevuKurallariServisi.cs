using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRandevuKurallariServisi
{
    // Hekim ve yerel başlangıç/bitiş saatine göre aralığın boş ve çalışma saatlerine uygun olup olmadığını bildirir.
    Task<bool> SaatMusaitMiAsync(
        int veterinerId,
        DateTime baslangicYerel,
        DateTime bitisYerel,
        int? haricRandevuId = null,
        CancellationToken cancellationToken = default);
    // Mevcut randevu durumundan istenen duruma geçişte varsa hata mesajını döndürür.
    string? DurumGecisiHataMesaji(
        RandevuDurumu mevcut,
        RandevuDurumu yeni,
        DateTime bitisZamaniUtc,
        DateTime simdiUtc);
}
