using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class RandevuKurallariServisi(AppDbContext dbContext) : IRandevuKurallariServisi
{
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

    public bool DurumGecisiGecerliMi(RandevuDurumu mevcut, RandevuDurumu yeni) =>
        mevcut switch
        {
            RandevuDurumu.Beklemede => yeni is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi,
            RandevuDurumu.Onaylandi => yeni is RandevuDurumu.Tamamlandi or RandevuDurumu.IptalEdildi,
            _ => false
        };

    public Task<bool> VeterinerKullanicisiMiAsync(int veterinerId, string kullaniciId) =>
        dbContext.Veterinerler.AnyAsync(item =>
            item.Id == veterinerId && item.UygulamaKullanicisiId == kullaniciId);
}
