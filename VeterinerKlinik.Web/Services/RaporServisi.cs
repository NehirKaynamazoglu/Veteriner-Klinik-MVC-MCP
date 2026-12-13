using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class RaporServisi(AppDbContext dbContext, IRandevuServisi randevuServisi) : IRaporServisi
{
    public async Task<RaporViewModel> RaporuGetirAsync()
    {
        await randevuServisi.GecmisOnayliRandevulariTamamlaAsync();

        var appointmentCounts = await dbContext.Randevular
            .AsNoTracking()
            .GroupBy(item => item.Durum)
            .Select(group => new RandevuDurumRaporu(group.Key, group.Count()))
            .ToListAsync();

        var serviceCounts = await dbContext.Randevular
            .AsNoTracking()
            .GroupBy(item => item.Hizmet!.Ad)
            .Select(group => new
            {
                HizmetAdi = group.Key,
                RandevuSayisi = group.Count(),
                Ciro = group.Where(item => item.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(item => (decimal?)item.Ucret) ?? 0m
            })
            .OrderByDescending(item => item.RandevuSayisi)
            .ToListAsync();

        var veterinarianCounts = await dbContext.Randevular
            .AsNoTracking()
            .GroupBy(item => item.Veteriner!.AdSoyad)
            .Select(group => new VeterinerRaporu(group.Key, group.Count()))
            .OrderByDescending(item => item.RandevuSayisi)
            .ToListAsync();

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
            ToplamRandevu = appointmentCounts.Sum(item => item.Adet),
            ToplamCiro = serviceCounts.Sum(item => item.Ciro),
            RandevuDurumlari = appointmentCounts,
            HizmetOzetleri = serviceCounts
                .Select(item => new HizmetRaporu(item.HizmetAdi, item.RandevuSayisi, item.Ciro))
                .ToList(),
            VeterinerOzetleri = veterinarianCounts,
            AsiUyarilari = vaccines
        };
    }
}
