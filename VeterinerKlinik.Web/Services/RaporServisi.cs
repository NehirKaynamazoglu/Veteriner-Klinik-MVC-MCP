using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class RaporServisi(AppDbContext dbContext, IRandevuServisi randevuServisi) : IRaporServisi
{
    public async Task<RaporViewModel> RaporuGetirAsync()
    {
        await randevuServisi.GecmisOnayliRandevulariTamamlaAsync();

        var randevular = await dbContext.Randevular
            .AsNoTracking()
            .Include(item => item.Hizmet)
            .Include(item => item.Veteriner)
            .ToListAsync();

        var appointmentCounts = randevular
            .GroupBy(item => item.Durum)
            .Select(group => new RandevuDurumRaporu(group.Key, group.Count()))
            .ToList();

        var serviceCounts = randevular
            .Where(item => item.Hizmet != null)
            .GroupBy(item => item.Hizmet!.Ad)
            .Select(group => new HizmetRaporu(
                group.Key,
                group.Count(),
                group.Where(item => item.Durum == VeterinerKlinik.Web.Models.Enums.RandevuDurumu.Tamamlandi)
                    .Sum(item => item.Ucret)))
            .OrderByDescending(item => item.RandevuSayisi)
            .ToList();

        var veterinarianCounts = randevular
            .Where(item => item.Veteriner != null)
            .GroupBy(item => item.Veteriner!.AdSoyad)
            .Select(group => new VeterinerRaporu(group.Key, group.Count()))
            .OrderByDescending(item => item.RandevuSayisi)
            .ToList();

        var today = DateOnly.FromDateTime(DateTime.Today);

        var vaccines = await dbContext.AsiKayitlari
            .AsNoTracking()
            .Include(item => item.EvcilHayvan)
            .Include(item => item.Veteriner)
            .Where(item => item.SonrakiDozTarihi.HasValue
                && item.SonrakiDozTarihi.Value <= today.AddDays(7))
            .OrderBy(item => item.SonrakiDozTarihi)
            .ToListAsync();

        var toplamHayvan = await dbContext.EvcilHayvanlar.CountAsync();

        return new RaporViewModel
        {
            ToplamHayvan = toplamHayvan,
            ToplamRandevu = randevular.Count,
            ToplamCiro = randevular
                .Where(item => item.Durum == VeterinerKlinik.Web.Models.Enums.RandevuDurumu.Tamamlandi)
                .Sum(item => item.Ucret),
            RandevuDurumlari = appointmentCounts,
            HizmetOzetleri = serviceCounts,
            VeterinerOzetleri = veterinarianCounts,
            AsiUyarilari = vaccines
        };
    }
}
