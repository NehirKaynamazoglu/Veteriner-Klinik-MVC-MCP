using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.ApiDtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public sealed class ApiSorguServisi(
    AppDbContext dbContext,
    TimeProvider timeProvider,
    IKullaniciVeriErisimiServisi erisimServisi,
    IRandevuServisi randevuServisi) : IApiSorguServisi
{
    // İsteğe bağlı uzmanlık, hizmet ve aktiflik filtreleriyle veterinerleri API yanıtı biçiminde getirir.
    public async Task<IReadOnlyList<VeterinerApiDto>> VeterinerleriGetirAsync(
        string? uzmanlik, int? hizmetId, bool? aktifMi, CancellationToken cancellationToken)
    {
        var query = dbContext.Veterinerler.AsNoTracking()
            .Include(item => item.Klinik)
            .Include(item => item.VeterinerHizmetler)
                .ThenInclude(item => item.Hizmet)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var search = SorguSayfalama.ILikeDeseni(uzmanlik);
            query = query.Where(item => EF.Functions.ILike(item.UzmanlikAlani, search, "\\"));
        }

        if (hizmetId.HasValue)
        {
            query = query.Where(item => item.VeterinerHizmetler.Any(link =>
                link.HizmetId == hizmetId.Value && link.Hizmet.AktifMi));
        }

        if (aktifMi.HasValue)
        {
            query = query.Where(item => item.AktifMi == aktifMi.Value);
        }

        var veterinarians = await query.OrderBy(item => item.AdSoyad).ToListAsync(cancellationToken);
        return veterinarians.Select(item => new VeterinerApiDto(
            item.Id,
            item.AdSoyad,
            item.UzmanlikAlani,
            item.KlinikId,
            item.Klinik.Ad,
            item.AktifMi,
            item.VeterinerHizmetler
                .Where(link => link.Hizmet.AktifMi)
                .Select(link => link.Hizmet.Ad)
                .OrderBy(name => name)
                .ToArray()))
            .ToArray();
    }

    // Hizmet süresini, çalışma saatlerini ve mevcut randevuları karşılaştırıp seçilen günün boş saatlerini hesaplar.
    public async Task<IReadOnlyList<VeterinerUygunlukApiDto>?> UygunluguGetirAsync(
        int hizmetId, DateOnly tarih, CancellationToken cancellationToken)
    {
        var serviceDuration = await dbContext.Hizmetler.AsNoTracking()
            .Where(item => item.Id == hizmetId && item.AktifMi)
            .Select(item => (int?)item.SureDakika)
            .FirstOrDefaultAsync(cancellationToken);
        if (!serviceDuration.HasValue)
        {
            return null;
        }

        // Gün sınırları yerel saatte hesaplanıp veritabanındaki saatlerle karşılaştırmak için UTC'ye çevrilir.
        var localDayStart = DateTime.SpecifyKind(tarih.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var localDayEnd = localDayStart.AddDays(1);
        var utcDayStart = TimeZoneInfo.ConvertTimeToUtc(localDayStart, TimeZoneInfo.Local);
        var utcDayEnd = TimeZoneInfo.ConvertTimeToUtc(localDayEnd, TimeZoneInfo.Local);
        var veterinarians = await dbContext.Veterinerler.AsNoTracking()
            .Include(item => item.Klinik)
            .Include(item => item.Musaitlikler.Where(slot =>
                slot.AktifMi && slot.Gun == tarih.DayOfWeek))
            .Where(item => item.AktifMi
                && item.Klinik.AktifMi
                && item.VeterinerHizmetler.Any(link =>
                    link.HizmetId == hizmetId && link.Hizmet.AktifMi))
            .OrderBy(item => item.AdSoyad)
            .ToListAsync(cancellationToken);

        var veterinarianIds = veterinarians.Select(item => item.Id).ToArray();
        var bookings = await dbContext.Randevular.AsNoTracking()
            .Where(appointment => veterinarianIds.Contains(appointment.VeterinerId)
                && appointment.Durum != RandevuDurumu.Reddedildi
                && appointment.Durum != RandevuDurumu.IptalEdildi
                && appointment.BaslangicZamani < utcDayEnd
                && appointment.BitisZamani > utcDayStart)
            .Select(appointment => new
            {
                appointment.VeterinerId,
                appointment.BaslangicZamani,
                appointment.BitisZamani
            })
            .ToListAsync(cancellationToken);
        // Randevuları veteriner bazında gruplayınca her hekimin boşluklarını ayrı hesaplamak kolaylaşıyor.
        var bookingsByVeterinarian = bookings
            .GroupBy(item => item.VeterinerId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(appointment => (
                        Start: TimeZoneInfo.ConvertTimeFromUtc(
                            DateTime.SpecifyKind(appointment.BaslangicZamani, DateTimeKind.Utc), TimeZoneInfo.Local),
                        End: TimeZoneInfo.ConvertTimeFromUtc(
                            DateTime.SpecifyKind(appointment.BitisZamani, DateTimeKind.Utc), TimeZoneInfo.Local)))
                    .OrderBy(appointment => appointment.Start)
                    .ToArray());

        // Bugün için geçmiş saatleri uygun seçeneklere dahil etmemek üzere yerel şu anı alıyoruz.
        var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), TimeZoneInfo.Local).DateTime;
        var isToday = tarih == DateOnly.FromDateTime(now);
        var results = new List<VeterinerUygunlukApiDto>();
        foreach (var veterinarian in veterinarians)
        {
            bookingsByVeterinarian.TryGetValue(veterinarian.Id, out var veterinarianBookings);
            veterinarianBookings ??= [];
            var freeSlots = new List<BosSaatAraligiApiDto>();

            foreach (var schedule in veterinarian.Musaitlikler)
            {
                var open = schedule.BaslangicSaati;
                var close = schedule.BitisSaati;
                if (!schedule.NobetciMi)
                {
                    if (open < veterinarian.Klinik.AcilisSaati)
                    {
                        open = veterinarian.Klinik.AcilisSaati;
                    }

                    if (close > veterinarian.Klinik.KapanisSaati)
                    {
                        close = veterinarian.Klinik.KapanisSaati;
                    }
                }

                if (isToday && open < TimeOnly.FromDateTime(now))
                {
                    open = TimeOnly.FromDateTime(now);
                }

                var cursor = localDayStart.Add(open.ToTimeSpan());
                var closeAt = localDayStart.Add(close.ToTimeSpan());
                foreach (var booking in veterinarianBookings)
                {
                    var bookingStart = booking.Start.Date == localDayStart.Date
                        ? booking.Start
                        : localDayStart;
                    var bookingEnd = booking.End.Date == localDayStart.Date
                        ? booking.End
                        : localDayEnd;
                    if (bookingEnd <= cursor || bookingStart >= closeAt)
                    {
                        continue;
                    }

                    if (bookingStart > cursor)
                    {
                        AddIfLongEnough(freeSlots, cursor, bookingStart, serviceDuration.Value);
                    }

                    if (bookingEnd > cursor)
                    {
                        cursor = bookingEnd;
                    }
                }

                AddIfLongEnough(freeSlots, cursor, closeAt, serviceDuration.Value);
            }

            if (freeSlots.Count > 0)
            {
                results.Add(new VeterinerUygunlukApiDto(veterinarian.Id, veterinarian.AdSoyad, freeSlots));
            }
        }

        return results;
    }

    // Verilen hayvan id'sinin erişilebilir olup olmadığını dikkate alarak sahibinin kullanıcı id'sini döndürür.
    public Task<string?> HayvanSahibiniGetirAsync(
        int evcilHayvanId, string? kullaniciId, string rol, CancellationToken cancellationToken) =>
        erisimServisi.ErisimliHayvanlar(kullaniciId, rol).AsNoTracking()
            .Where(item => item.Id == evcilHayvanId)
            .Select(item => item.SahipId)
            .FirstOrDefaultAsync(cancellationToken);

    // Hayvanın aşı geçmişini ve yaklaşan/geciken dozları API yanıtı olarak hazırlar.
    public async Task<EvcilHayvanAsiApiDto?> AsiGecmisiniGetirAsync(
        int evcilHayvanId, string? kullaniciId, string rol, CancellationToken cancellationToken)
    {
        var pet = await erisimServisi.ErisimliHayvanlar(kullaniciId, rol).AsNoTracking()
            .Where(item => item.Id == evcilHayvanId)
            .Select(item => new
            {
                item.Id,
                item.Ad,
                Asilar = item.AsiKayitlari
                    .OrderByDescending(vaccine => vaccine.UygulamaTarihi)
                    .Select(vaccine => new AsiKaydiApiDto(
                        vaccine.Id,
                        vaccine.AsiAdi,
                        vaccine.UygulamaTarihi,
                        vaccine.SonrakiDozTarihi,
                        vaccine.Veteriner.AdSoyad,
                        vaccine.Not))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (pet is null)
        {
            return null;
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(), TimeZoneInfo.Local).DateTime);
        return new EvcilHayvanAsiApiDto(
            pet.Id,
            pet.Ad,
            pet.Asilar,
            pet.Asilar.Where(item => item.SonrakiDozTarihi.HasValue
                && item.SonrakiDozTarihi.Value >= today
                && item.SonrakiDozTarihi.Value <= today.AddDays(7)).ToArray(),
            pet.Asilar.Where(item => item.SonrakiDozTarihi.HasValue
                && item.SonrakiDozTarihi.Value < today).ToArray());
    }

    // Erişilebilir randevuları hizmete göre gruplayıp tamamlananların gelir toplamını hesaplar.
    public async Task<IReadOnlyList<HizmetCiroApiDto>> HizmetCiroRaporuGetirAsync(
        string? kullaniciId, string rol, CancellationToken cancellationToken)
    {
        await randevuServisi.GecmisOnayliRandevulariTamamlaAsync(cancellationToken);
        return await erisimServisi.ErisimliRandevular(kullaniciId, rol).AsNoTracking()
            .GroupBy(item => new { item.HizmetId, item.Hizmet.Ad })
            .Select(group => new HizmetCiroApiDto(
                group.Key.HizmetId,
                group.Key.Ad,
                group.Count(),
                group.Count(item => item.Durum == RandevuDurumu.Tamamlandi),
                group.Where(item => item.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(item => (decimal?)item.Ucret) ?? 0m))
            .OrderByDescending(item => item.ToplamRandevuSayisi)
            .ToListAsync(cancellationToken);
    }

    // Eski onaylı randevuların durumunu güncelledikten sonra erişilebilir randevuları DTO listesi olarak verir.
    public async Task<IReadOnlyList<RandevuApiDto>> RandevulariGetirAsync(
        string? kullaniciId, string rol, CancellationToken cancellationToken)
    {
        await randevuServisi.GecmisOnayliRandevulariTamamlaAsync(cancellationToken);
        var appointments = await RandevuSorgusu(
                erisimServisi.ErisimliRandevular(kullaniciId, rol))
            .OrderByDescending(item => item.BaslangicZamani)
            .ToListAsync(cancellationToken);
        return appointments.Select(RandevuyuDtoyaCevir).ToArray();
    }

    // Id ile erişilebilir tek randevuyu bulur ve API'nin kullandığı DTO'ya dönüştürür.
    public async Task<RandevuApiDto?> RandevuGetirAsync(
        int id, string? kullaniciId, string rol, CancellationToken cancellationToken)
    {
        await randevuServisi.GecmisOnayliRandevulariTamamlaAsync(cancellationToken);
        var appointment = await RandevuSorgusu(
                erisimServisi.ErisimliRandevular(kullaniciId, rol))
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return appointment is null ? null : RandevuyuDtoyaCevir(appointment);
    }

    // Randevu sorgusunda hayvan, veteriner ve hizmet bilgilerini de beraber yükler.
    private static IQueryable<Randevu> RandevuSorgusu(IQueryable<Randevu> query) =>
        query.AsNoTracking()
            .Include(item => item.EvcilHayvan)
            .Include(item => item.Veteriner)
            .Include(item => item.Hizmet);

    // Veritabanı randevusunu API'nin dışarıya döndürdüğü sade veri nesnesine çevirir.
    private static RandevuApiDto RandevuyuDtoyaCevir(Randevu item) =>
        new(
            item.Id,
            item.EvcilHayvanId,
            item.EvcilHayvan.Ad,
            item.EvcilHayvan.SahipId,
            item.VeterinerId,
            item.Veteriner.AdSoyad,
            item.HizmetId,
            item.Hizmet.Ad,
            new DateTimeOffset(DateTime.SpecifyKind(item.BaslangicZamani, DateTimeKind.Utc)),
            new DateTimeOffset(DateTime.SpecifyKind(item.BitisZamani, DateTimeKind.Utc)),
            item.Ucret,
            item.Durum,
            item.Sikayet);

    // Aralık pozitif ve hizmet süresini karşılıyorsa boş saatler listesine ekler.
    private static void AddIfLongEnough(
        ICollection<BosSaatAraligiApiDto> slots, DateTime start, DateTime end, int durationMinutes)
    {
        if (end > start && end - start >= TimeSpan.FromMinutes(durationMinutes))
        {
            slots.Add(new BosSaatAraligiApiDto(TimeOnly.FromDateTime(start), TimeOnly.FromDateTime(end)));
        }
    }
}
