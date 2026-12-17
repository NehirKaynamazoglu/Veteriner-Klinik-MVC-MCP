using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class RandevuKurallariServisi(AppDbContext dbContext) : IRandevuKurallariServisi
{
    // İstenen yerel saat aralığının çalışma saatlerine uyduğunu ve başka randevuyla çakışmadığını kontrol eder.
    public async Task<bool> SaatMusaitMiAsync(
        int veterinerId,
        DateTime baslangicYerel,
        DateTime bitisYerel,
        int? haricRandevuId = null,
        CancellationToken cancellationToken = default)
    {
        var baslangic = DateTime.SpecifyKind(baslangicYerel, DateTimeKind.Unspecified);
        var bitis = DateTime.SpecifyKind(bitisYerel, DateTimeKind.Unspecified);
        if (bitis <= baslangic
            || baslangic.Date != bitis.Date
            || TimeZoneInfo.Local.IsInvalidTime(baslangic)
            || TimeZoneInfo.Local.IsInvalidTime(bitis))
        {
            return false;
        }

        // Saatleri veritabanındaki randevu zamanlarıyla aynı biçimde karşılaştırmak için UTC'ye dönüştürüyoruz.
        var baslangicUtc = TimeZoneInfo.ConvertTimeToUtc(baslangic, TimeZoneInfo.Local);
        var bitisUtc = TimeZoneInfo.ConvertTimeToUtc(bitis, TimeZoneInfo.Local);
        var veterinarian = await dbContext.Veterinerler
            .Include(item => item.Klinik)
            .FirstOrDefaultAsync(
                item => item.Id == veterinerId && item.AktifMi && item.Klinik.AktifMi,
                cancellationToken);
        if (veterinarian is null)
        {
            return false;
        }

        var startTime = TimeOnly.FromDateTime(baslangic);
        var endTime = TimeOnly.FromDateTime(bitis);
        var hasAvailability = await dbContext.VeterinerMusaitlikleri.AnyAsync(item =>
            item.VeterinerId == veterinerId
            && item.AktifMi
            && item.Gun == baslangic.DayOfWeek
            && item.BaslangicSaati <= startTime
            && item.BitisSaati >= endTime
            && (item.NobetciMi
                || (startTime >= veterinarian.Klinik.AcilisSaati
                    && endTime <= veterinarian.Klinik.KapanisSaati)), cancellationToken);
        if (!hasAvailability)
        {
            return false;
        }

        return !await dbContext.Randevular.AnyAsync(item =>
            item.VeterinerId == veterinerId
            && item.Id != haricRandevuId
            && item.Durum != RandevuDurumu.Reddedildi
            && item.Durum != RandevuDurumu.IptalEdildi
            && baslangicUtc < item.BitisZamani
            && bitisUtc > item.BaslangicZamani, cancellationToken);
    }

    // Mevcut durumdan istenen yeni duruma geçişin kurala uyup uymadığını açık bir hata mesajıyla bildirir.
    public string? DurumGecisiHataMesaji(
        RandevuDurumu mevcut,
        RandevuDurumu yeni,
        DateTime bitisZamaniUtc,
        DateTime simdiUtc)
    {
        if (yeni == RandevuDurumu.Tamamlandi && bitisZamaniUtc > simdiUtc)
        {
            return "Randevu, bitiş zamanı geçmeden Tamamlandı durumuna alınamaz.";
        }

        var gecerli = mevcut switch
        {
            RandevuDurumu.Beklemede => yeni is RandevuDurumu.Onaylandi
                or RandevuDurumu.Reddedildi
                or RandevuDurumu.IptalEdildi,
            RandevuDurumu.Onaylandi => yeni is RandevuDurumu.Tamamlandi
                or RandevuDurumu.IptalEdildi,
            _ => false
        };

        return gecerli
            ? null
            : "Bu randevu için seçilen durum geçişine izin verilmiyor.";
    }
}
