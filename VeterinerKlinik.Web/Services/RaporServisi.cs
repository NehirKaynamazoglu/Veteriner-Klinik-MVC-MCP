using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class RaporServisi(
    AppDbContext dbContext,
    IRandevuServisi randevuServisi,
    IKullaniciVeriErisimiServisi erisimServisi) : IRaporServisi
{
    // Kullanıcının erişebildiği hayvan, randevu, gelir ve aşı bilgilerini gruplayıp rapor ekranı için hazırlar.
    public async Task<RaporViewModel> RaporuGetirAsync(
        string kullaniciId, string rol, CancellationToken cancellationToken = default)
    {
        await randevuServisi.GecmisOnayliRandevulariTamamlaAsync(cancellationToken);
        var appointments = erisimServisi.ErisimliRandevular(kullaniciId, rol).AsNoTracking();

        var appointmentCounts = await appointments
            .GroupBy(item => item.Durum)
            .Select(group => new RandevuDurumRaporu(group.Key, group.Count()))
            .ToListAsync(cancellationToken);

        var serviceCounts = await appointments
            .GroupBy(item => item.Hizmet!.Ad)
            .Select(group => new
            {
                HizmetAdi = group.Key,
                RandevuSayisi = group.Count(),
                Ciro = group.Where(item => item.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(item => (decimal?)item.Ucret) ?? 0m
            })
            .OrderByDescending(item => item.RandevuSayisi)
            .ToListAsync(cancellationToken);

        var veterinarianCounts = await appointments
            .GroupBy(item => item.Veteriner.AdSoyad)
            .Select(group => new
            {
                VeterinerAdi = group.Key,
                RandevuSayisi = group.Count()
            })
            .OrderByDescending(item => item.RandevuSayisi)
            .Select(item => new VeterinerRaporu(item.VeterinerAdi, item.RandevuSayisi))
            .ToListAsync(cancellationToken);

        // Yaklaşan dozları hesaplarken bugünün tarihini başlangıç noktası olarak kullanıyoruz.
        var today = DateOnly.FromDateTime(DateTime.Now);
        var accessiblePetIds = erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
            .Select(item => item.Id);

        var vaccines = await dbContext.AsiKayitlari
            .AsNoTracking()
            .Include(item => item.EvcilHayvan)
            .Include(item => item.Veteriner)
            .Where(item => accessiblePetIds.Contains(item.EvcilHayvanId)
                && item.SonrakiDozTarihi.HasValue
                && item.SonrakiDozTarihi.Value <= today.AddDays(7))
            .OrderBy(item => item.SonrakiDozTarihi)
            .ToListAsync(cancellationToken);

        var toplamHayvan = await erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
            .CountAsync(cancellationToken);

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
