using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class KlinikServisi(AppDbContext dbContext) : IKlinikServisi
{
    public async Task<IReadOnlyList<Klinik>> ListeleAsync(bool aktifler) =>
        await dbContext.Klinikler.AsNoTracking()
            .Where(item => !aktifler || item.AktifMi)
            .OrderBy(item => item.Ad)
            .ToListAsync();

    public Task<Klinik?> GetirAsync(int id) =>
        dbContext.Klinikler.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);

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
