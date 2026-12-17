using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class VeterinerHizmetTalepServisi(AppDbContext dbContext) : IVeterinerHizmetTalepServisi
{
    // Bu veterinerin henüz sunmadığı ve bekleyen talebi olmayan aktif hizmetleri listeler.
    public async Task<IReadOnlyList<Hizmet>> TalepEdilebilirHizmetleriListeleAsync(string kullaniciId)
    {
        var veterinarianId = await dbContext.Veterinerler
            .Where(item => item.UygulamaKullanicisiId == kullaniciId && item.AktifMi)
            .Select(item => (int?)item.Id)
            .FirstOrDefaultAsync();
        if (!veterinarianId.HasValue)
        {
            return [];
        }

        return await dbContext.Hizmetler.AsNoTracking()
            .Where(service => service.AktifMi
                && !dbContext.VeterinerHizmetler.Any(match =>
                    match.VeterinerId == veterinarianId.Value && match.HizmetId == service.Id)
                && !dbContext.VeterinerHizmetTalepleri.Any(request =>
                    request.VeterinerId == veterinarianId.Value
                    && request.HizmetId == service.Id
                    && request.Durum == VeterinerHizmetTalepDurumu.Bekliyor))
            .OrderBy(item => item.Ad)
            .ToListAsync();
    }

    // Oturumdaki veterinere ait talepleri, hizmet ve veteriner bilgileriyle beraber listeler.
    public async Task<IReadOnlyList<VeterinerHizmetTalebi>> VeterinerTalepleriniListeleAsync(string kullaniciId) =>
        await dbContext.VeterinerHizmetTalepleri.AsNoTracking()
            .Include(item => item.Hizmet)
            .Include(item => item.Veteriner)
            .Where(item => item.Veteriner.UygulamaKullanicisiId == kullaniciId)
            .OrderByDescending(item => item.OlusturulmaZamani)
            .ToListAsync();

    // Yönetim ekranında karar bekleyen talepleri eski tarihten yeniye doğru sıralar.
    public async Task<IReadOnlyList<VeterinerHizmetTalebi>> BekleyenTalepleriListeleAsync() =>
        await dbContext.VeterinerHizmetTalepleri.AsNoTracking()
            .Include(item => item.Veteriner)
            .Include(item => item.Hizmet)
            .Where(item => item.Durum == VeterinerHizmetTalepDurumu.Bekliyor)
            .OrderBy(item => item.OlusturulmaZamani)
            .ToListAsync();

    // Veteriner için hizmet talebi oluşturur; geçersiz veya yinelenen talepte false döner.
    public async Task<bool> TalepOlusturAsync(string kullaniciId, int hizmetId)
    {
        var veterinarian = await dbContext.Veterinerler
            .FirstOrDefaultAsync(item => item.UygulamaKullanicisiId == kullaniciId && item.AktifMi);
        var serviceExists = await dbContext.Hizmetler.AnyAsync(item => item.Id == hizmetId && item.AktifMi);
        if (veterinarian is null || !serviceExists
            || await dbContext.VeterinerHizmetler.AnyAsync(item =>
                item.VeterinerId == veterinarian.Id && item.HizmetId == hizmetId)
            || await dbContext.VeterinerHizmetTalepleri.AnyAsync(item =>
                item.VeterinerId == veterinarian.Id
                && item.HizmetId == hizmetId
                && item.Durum == VeterinerHizmetTalepDurumu.Bekliyor))
        {
            return false;
        }

        dbContext.VeterinerHizmetTalepleri.Add(new VeterinerHizmetTalebi
        {
            VeterinerId = veterinarian.Id,
            HizmetId = hizmetId
        });
        await dbContext.SaveChangesAsync();
        return true;
    }

    // Yönetici kararına göre talebi onaylar veya reddeder; onayda veteriner-hizmet bağlantısını da ekler.
    public async Task<bool> TalepKarariniVerAsync(int talepId, bool onayla)
    {
        var request = await dbContext.VeterinerHizmetTalepleri
            .Include(item => item.Veteriner)
            .Include(item => item.Hizmet)
            .FirstOrDefaultAsync(item =>
                item.Id == talepId && item.Durum == VeterinerHizmetTalepDurumu.Bekliyor);
        if (request is null)
        {
            return false;
        }

        if (onayla)
        {
            if (!request.Veteriner.AktifMi || !request.Hizmet.AktifMi)
            {
                return false;
            }

            var match = await dbContext.VeterinerHizmetler.FirstOrDefaultAsync(item =>
                item.VeterinerId == request.VeterinerId && item.HizmetId == request.HizmetId);
            if (match is null)
            {
                dbContext.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = request.VeterinerId,
                    HizmetId = request.HizmetId
                });
            }

            request.Durum = VeterinerHizmetTalepDurumu.Onaylandi;
        }
        else
        {
            request.Durum = VeterinerHizmetTalepDurumu.Reddedildi;
        }

        await dbContext.SaveChangesAsync();
        return true;
    }
}
