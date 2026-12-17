using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services;

internal static class SorguSayfalama
{
    // Arama metnini veritabanı LIKE deseninde özel anlam taşıyan karakterlerden kaçırarak hazırlar.
    public static string ILikeDeseni(string? arama)
    {
        var metin = arama?.Trim() ?? string.Empty;
        metin = metin.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
        return $"%{metin}%";
    }

    // Sorgunun toplamını bulur, istenen sayfayı sınırlar ve sonuçları sayfalama bilgileriyle birlikte döndürür.
    public static async Task<SayfaliListe<T>> SayfalaAsync<T>(
        IQueryable<T> sorgu,
        string? arama,
        int sayfa,
        int sayfaBoyutu = 10,
        CancellationToken cancellationToken = default)
    {
        sayfaBoyutu = Math.Clamp(sayfaBoyutu, 1, 100);
        var toplamKayit = await sorgu.CountAsync(cancellationToken);
        var toplamSayfa = Math.Max(1, (int)Math.Ceiling(toplamKayit / (double)sayfaBoyutu));
        sayfa = Math.Clamp(sayfa, 1, toplamSayfa);
        var kayitlar = await sorgu
            .Skip((sayfa - 1) * sayfaBoyutu)
            .Take(sayfaBoyutu)
            .ToListAsync(cancellationToken);
        return new SayfaliListe<T>(kayitlar, sayfa, sayfaBoyutu, toplamKayit, arama);
    }
}
