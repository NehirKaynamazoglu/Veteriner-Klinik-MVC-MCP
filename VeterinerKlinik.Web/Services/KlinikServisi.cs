using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class KlinikServisi(AppDbContext dbContext) : IKlinikServisi
{
    // Klinikleri aktiflik seçeneğine göre ada göre sıralayıp listeler.
    public async Task<IReadOnlyList<Klinik>> ListeleAsync(bool aktifler) =>
        await dbContext.Klinikler.AsNoTracking()
            .Where(item => !aktifler || item.AktifMi)
            .OrderBy(item => item.Ad)
            .ToListAsync();

    // Arama filtresi ve sayfa numarasıyla klinikleri sayfalı olarak getirir.
    public async Task<SayfaliListe<Klinik>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Klinikler.AsNoTracking()
            .Where(item => !aktifler || item.AktifMi);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var pattern = SorguSayfalama.ILikeDeseni(arama);
            query = query.Where(item =>
                EF.Functions.ILike(item.Ad, pattern, "\\")
                || EF.Functions.ILike(item.Adres, pattern, "\\")
                || EF.Functions.ILike(item.Telefon, pattern, "\\"));
        }

        return await SorguSayfalama.SayfalaAsync(
            query.OrderBy(item => item.Ad), arama, sayfa, cancellationToken: cancellationToken);
    }

    // Id ile tek klinik kaydını bulur.
    public Task<Klinik?> GetirAsync(int id) =>
        dbContext.Klinikler.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);

    // Açılış/kapanış saatlerini kontrol edip klinik kaydını yeni olarak ekler veya günceller.
    public async Task<Klinik> KaydetAsync(Klinik klinik)
    {
        if (klinik.AcilisSaati >= klinik.KapanisSaati)
        {
            throw new InvalidOperationException("Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (klinik.Id == 0)
        {
            dbContext.Klinikler.Add(klinik);
        }
        else
        {
            dbContext.Klinikler.Update(klinik);
        }

        await dbContext.SaveChangesAsync();
        return klinik;
    }

    // Bağlı veteriner profili yoksa kliniği siler; varsa ilişkinin bozulmaması için işlemi durdurur.
    public async Task SilAsync(int id)
    {
        var klinik = await dbContext.Klinikler.FirstOrDefaultAsync(item => item.Id == id)
            ?? throw new InvalidOperationException("Klinik bulunamadı.");
        if (await dbContext.Veterinerler.AnyAsync(item => item.KlinikId == id))
        {
            throw new InvalidOperationException("Bu kliniğe bağlı veteriner bulunduğundan klinik silinemez.");
        }

        dbContext.Klinikler.Remove(klinik);
        await dbContext.SaveChangesAsync();
    }
}
