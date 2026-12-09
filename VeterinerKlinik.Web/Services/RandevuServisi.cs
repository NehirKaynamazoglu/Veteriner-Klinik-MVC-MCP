using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class RandevuServisi(
    AppDbContext dbContext,
    IRandevuKurallariServisi randevuKurallariServisi) : IRandevuServisi
{
    public async Task<IReadOnlyList<Randevu>> ListeleAsync(string kullaniciId, string rol)
    {
        var query = RandevuSorgusu();
        if (rol == KullaniciRolleri.Veteriner)
        {
            query = query.Where(item => item.Veteriner.UygulamaKullanicisiId == kullaniciId);
        }
        else if (rol == KullaniciRolleri.Uye)
        {
            query = query.Where(item => item.EvcilHayvan.SahipId == kullaniciId);
        }

        return await query.OrderByDescending(item => item.BaslangicZamani).ToListAsync();
    }

    public async Task<Randevu?> GetirAsync(int id, string kullaniciId, string rol)
    {
        var query = RandevuSorgusu().Where(item => item.Id == id);
        if (rol == KullaniciRolleri.Veteriner)
        {
            query = query.Where(item => item.Veteriner.UygulamaKullanicisiId == kullaniciId);
        }
        else if (rol == KullaniciRolleri.Uye)
        {
            query = query.Where(item => item.EvcilHayvan.SahipId == kullaniciId);
        }

        return await query.FirstOrDefaultAsync();
    }

    public async Task<bool> OlusturAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        bool yoneticiMi)
    {
        var petExists = await dbContext.EvcilHayvanlar.AnyAsync(item =>
            item.Id == evcilHayvanId && (yoneticiMi || item.SahipId == kullaniciId));
        if (!petExists)
        {
            return false;
        }

        var veterinarian = await dbContext.Veterinerler
            .Include(item => item.VeterinerHizmetler)
            .FirstOrDefaultAsync(item => item.Id == veterinerId && item.AktifMi);
        var service = await dbContext.Hizmetler
            .FirstOrDefaultAsync(item => item.Id == hizmetId && item.AktifMi);
        if (veterinarian is null
            || service is null
            || !veterinarian.VeterinerHizmetler.Any(item => item.HizmetId == hizmetId))
        {
            return false;
        }

        var localStart = DateTime.SpecifyKind(baslangicYerel, DateTimeKind.Unspecified);
        var localEnd = localStart.AddMinutes(service.SureDakika);
        if (localStart <= DateTime.Now
            || !await randevuKurallariServisi.SaatMusaitMiAsync(veterinerId, localStart, localEnd))
        {
            return false;
        }

        var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, TimeZoneInfo.Local);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(localEnd, TimeZoneInfo.Local);
        dbContext.Randevular.Add(new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = startUtc,
            BitisZamani = endUtc,
            Ucret = service.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            Sikayet = sikayet?.Trim()
        });
        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        string rol)
    {
        var appointment = await dbContext.Randevular
            .Include(item => item.EvcilHayvan)
            .Include(item => item.Veteriner)
            .FirstOrDefaultAsync(item => item.Id == randevuId);
        if (appointment is null)
        {
            return false;
        }

        var allowed = rol switch
        {
            KullaniciRolleri.Admin => true,
            KullaniciRolleri.Veteriner => appointment.Veteriner.UygulamaKullanicisiId == kullaniciId,
            KullaniciRolleri.Uye => appointment.EvcilHayvan.SahipId == kullaniciId
                && yeniDurum == RandevuDurumu.IptalEdildi,
            _ => false
        };
        if (!allowed || !randevuKurallariServisi.DurumGecisiGecerliMi(appointment.Durum, yeniDurum))
        {
            return false;
        }

        appointment.Durum = yeniDurum;
        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task SilAsync(int id)
    {
        var randevu = await dbContext.Randevular.FirstOrDefaultAsync(item => item.Id == id)
            ?? throw new InvalidOperationException("Randevu bulunamadı.");
        dbContext.Randevular.Remove(randevu);
        await dbContext.SaveChangesAsync();
    }

    private IQueryable<Randevu> RandevuSorgusu() =>
        dbContext.Randevular.AsNoTracking()
            .Include(item => item.EvcilHayvan)
                .ThenInclude(item => item.Sahip)
            .Include(item => item.Veteriner)
            .Include(item => item.Hizmet);
}
