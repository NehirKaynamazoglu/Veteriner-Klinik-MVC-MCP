using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class HizmetServisi(AppDbContext dbContext) : IHizmetServisi
{
    public async Task<IReadOnlyList<Hizmet>> ListeleAsync(bool aktifler) =>
        await dbContext.Hizmetler.AsNoTracking()
            .Where(item => !aktifler || item.AktifMi)
            .OrderBy(item => item.Ad)
            .ToListAsync();

    public Task<Hizmet?> GetirAsync(int id) =>
        dbContext.Hizmetler.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);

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
}
