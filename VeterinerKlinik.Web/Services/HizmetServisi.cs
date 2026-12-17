using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class HizmetServisi(AppDbContext dbContext) : IHizmetServisi
{
    // Hizmetleri aktiflik seçeneğine göre ada göre sıralayıp listeler.
    public async Task<IReadOnlyList<Hizmet>> ListeleAsync(bool aktifler) =>
        await dbContext.Hizmetler.AsNoTracking()
            .Where(item => !aktifler || item.AktifMi)
            .OrderBy(item => item.Ad)
            .ToListAsync();

    // Arama metni ve sayfa numarasıyla hizmetleri sayfalı olarak getirir.
    public async Task<SayfaliListe<Hizmet>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Hizmetler.AsNoTracking()
            .Where(item => !aktifler || item.AktifMi);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var pattern = SorguSayfalama.ILikeDeseni(arama);
            query = query.Where(item =>
                EF.Functions.ILike(item.Ad, pattern, "\\")
                || (item.Aciklama != null && EF.Functions.ILike(item.Aciklama, pattern, "\\")));
        }

        return await SorguSayfalama.SayfalaAsync(
            query.OrderBy(item => item.Ad), arama, sayfa, cancellationToken: cancellationToken);
    }

    // Id ile tek hizmet kaydını bulur.
    public Task<Hizmet?> GetirAsync(int id) =>
        dbContext.Hizmetler.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);

    // Süre ve ücret bilgisini kontrol edip hizmeti yeni kayıt olarak ekler veya günceller.
    public async Task<Hizmet> KaydetAsync(Hizmet hizmet)
    {
        if (hizmet.SureDakika is < 1 or > 1440 || hizmet.Ucret < 0)
        {
            throw new InvalidOperationException("Hizmet süresi ve ücreti geçerli olmalıdır.");
        }

        if (hizmet.Id == 0)
        {
            dbContext.Hizmetler.Add(hizmet);
        }
        else
        {
            dbContext.Hizmetler.Update(hizmet);
        }

        await dbContext.SaveChangesAsync();
        return hizmet;
    }

    // Başka kayıtlarda kullanılan hizmeti silmez; bağlantısı yoksa veritabanından kaldırır.
    public async Task SilAsync(int id)
    {
        var hizmet = await dbContext.Hizmetler.FirstOrDefaultAsync(item => item.Id == id)
            ?? throw new InvalidOperationException("Hizmet bulunamadı.");
        if (await dbContext.Randevular.AnyAsync(item => item.HizmetId == id)
            || await dbContext.VeterinerHizmetler.AnyAsync(item => item.HizmetId == id))
        {
            throw new InvalidOperationException(
                "Bu hizmet randevularda veya veteriner hizmetlerinde kullanıldığı için silinemez.");
        }

        dbContext.Hizmetler.Remove(hizmet);
        await dbContext.SaveChangesAsync();
    }
}
