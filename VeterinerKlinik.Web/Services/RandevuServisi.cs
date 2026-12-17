using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class RandevuServisi(
    AppDbContext dbContext,
    IRandevuKurallariServisi randevuKurallariServisi,
    IKullaniciVeriErisimiServisi erisimServisi,
    TimeProvider timeProvider) : IRandevuServisi
{
    // Yetkili kullanıcının randevularını arama ve sayfa numarasına göre getirir.
    public async Task<SayfaliListe<Randevu>> SayfaliListeleAsync(
        string kullaniciId, string rol, string? arama, int sayfa, CancellationToken cancellationToken = default)
    {
        await GecmisOnayliRandevulariTamamlaAsync(cancellationToken);
        var query = RandevuSorgusu(erisimServisi.ErisimliRandevular(kullaniciId, rol));
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var pattern = SorguSayfalama.ILikeDeseni(arama);
            var matchingStatuses = Enum.GetValues<RandevuDurumu>()
                .Where(status => status.ToString().Contains(arama, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            query = query.Where(item =>
                EF.Functions.ILike(item.EvcilHayvan.Ad, pattern, "\\")
                || EF.Functions.ILike(item.EvcilHayvan.Sahip.Ad, pattern, "\\")
                || EF.Functions.ILike(item.EvcilHayvan.Sahip.Soyad, pattern, "\\")
                || EF.Functions.ILike(item.Veteriner.AdSoyad, pattern, "\\")
                || EF.Functions.ILike(item.Hizmet.Ad, pattern, "\\")
                || matchingStatuses.Contains(item.Durum));
        }

        return await SorguSayfalama.SayfalaAsync(
            query.OrderByDescending(item => item.BaslangicZamani),
            arama,
            sayfa,
            cancellationToken: cancellationToken);
    }

    // Id ile yetki kapsamındaki randevuyu bulur; önce süresi geçmiş onayları tamamlandı yapar.
    public async Task<Randevu?> GetirAsync(
        int id, string kullaniciId, string rol, CancellationToken cancellationToken = default)
    {
        await GecmisOnayliRandevulariTamamlaAsync(cancellationToken);
        return await RandevuSorgusu(erisimServisi.ErisimliRandevular(kullaniciId, rol))
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    // Web formundan gelen randevuyu ortak kurallarla oluşturur; işlem başarılıysa true verir.
    public async Task<bool> OlusturAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        string rol,
        CancellationToken cancellationToken = default) =>
        await RandevuOlusturAsync(
            evcilHayvanId,
            veterinerId,
            hizmetId,
            baslangicYerel,
            sikayet,
            kullaniciId,
            rol,
            null,
            cancellationToken) is not null;

    // API çağrısı için oluşturma işlemini yapar ve oluşan randevuyu döndürür; uygun değilse null gelir.
    public Task<Randevu?> OlusturApiAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        string rol,
        string? uyeId,
        CancellationToken cancellationToken = default) =>
        RandevuOlusturAsync(
            evcilHayvanId,
            veterinerId,
            hizmetId,
            baslangicYerel,
            sikayet,
            kullaniciId,
            rol,
            uyeId,
            cancellationToken);

    // Hayvan, hekim, hizmet ve saat uygunluğunu kontrol edip veritabanına yeni randevu ekler.
    private async Task<Randevu?> RandevuOlusturAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        string rol,
        string? uyeId,
        CancellationToken cancellationToken)
    {
        var accessiblePets = erisimServisi.ErisimliHayvanlar(kullaniciId, rol);
        if (!string.IsNullOrWhiteSpace(uyeId))
        {
            accessiblePets = accessiblePets.Where(item => item.SahipId == uyeId);
        }

        var petExists = await accessiblePets.AnyAsync(item => item.Id == evcilHayvanId, cancellationToken);
        if (!petExists)
        {
            return null;
        }

        var veterinarian = await dbContext.Veterinerler
            .Include(item => item.VeterinerHizmetler)
            .FirstOrDefaultAsync(item => item.Id == veterinerId && item.AktifMi, cancellationToken);
        var service = await dbContext.Hizmetler
            .FirstOrDefaultAsync(item => item.Id == hizmetId && item.AktifMi, cancellationToken);
        if (veterinarian is null
            || service is null
            || !veterinarian.VeterinerHizmetler.Any(item => item.HizmetId == hizmetId))
        {
            return null;
        }

        if (rol == KullaniciRolleri.Veteriner
            && veterinarian.UygulamaKullanicisiId != kullaniciId)
        {
            return null;
        }

        // Başlangıç ve bitişi yerel klinik saatine göre hesaplayıp daha sonra veritabanı için UTC'ye çeviriyoruz.
        var localStart = DateTime.SpecifyKind(baslangicYerel, DateTimeKind.Unspecified);
        var localEnd = localStart.AddMinutes(service.SureDakika);
        var localNow = timeProvider.GetLocalNow().DateTime;
        if (localStart <= DateTime.SpecifyKind(localNow, DateTimeKind.Unspecified))
        {
            return null;
        }

        var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, TimeZoneInfo.Local);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(localEnd, TimeZoneInfo.Local);
        // Aynı hekim ve gün için eşzamanlı iki isteğin aynı boşluğu kapmaması için kaydı tek işlemde yürütüyoruz.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({veterinerId}, {DateOnly.FromDateTime(localStart).DayNumber})",
            cancellationToken);
        if (!await randevuKurallariServisi.SaatMusaitMiAsync(
                veterinerId, localStart, localEnd, cancellationToken: cancellationToken))
        {
            return null;
        }

        var appointment = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = startUtc,
            BitisZamani = endUtc,
            Ucret = service.Ucret,
            Durum = RandevuDurumu.Beklemede,
            Sikayet = sikayet?.Trim()
        };
        dbContext.Randevular.Add(appointment);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return appointment;
    }

    // Randevunun yeni durumunu ve işlem yapan kişinin yetkisini kontrol edip sonucu mesajla birlikte döndürür.
    public async Task<RandevuDurumGuncellemeSonucu> DurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        string rol,
        string? muayeneNotu = null)
    {
        var appointment = await erisimServisi.ErisimliRandevular(kullaniciId, rol)
            .Include(item => item.EvcilHayvan)
            .Include(item => item.Veteriner)
            .FirstOrDefaultAsync(item => item.Id == randevuId);
        if (appointment is null)
        {
            return new(false, "Randevu bulunamadı veya bu randevu üzerinde işlem yapma yetkiniz yok.");
        }

        var allowed = rol switch
        {
            KullaniciRolleri.Admin => true,
            KullaniciRolleri.Veteriner => appointment.Veteriner.UygulamaKullanicisiId == kullaniciId,
            KullaniciRolleri.Uye => appointment.EvcilHayvan.SahipId == kullaniciId
                && yeniDurum == RandevuDurumu.IptalEdildi,
            _ => false
        };
        if (!allowed)
        {
            return new(false, "Bu randevu üzerinde işlem yapma yetkiniz yok.");
        }

        var transitionError = randevuKurallariServisi.DurumGecisiHataMesaji(
            appointment.Durum,
            yeniDurum,
            appointment.BitisZamani,
            timeProvider.GetUtcNow().UtcDateTime);
        if (transitionError is not null)
        {
            return new(false, transitionError);
        }

        appointment.Durum = yeniDurum;
        if (yeniDurum == RandevuDurumu.Tamamlandi && rol is KullaniciRolleri.Admin or KullaniciRolleri.Veteriner)
        {
            appointment.MuayeneNotu = muayeneNotu?.Trim();
        }

        await dbContext.SaveChangesAsync();
        return new(true, "Randevu durumu güncellendi.");
    }

    // Tamamlanmış randevunun muayene notunu yalnızca yönetici veya ilgili veteriner için günceller.
    public async Task<bool> MuayeneNotuGuncelleAsync(
        int randevuId,
        string? muayeneNotu,
        string kullaniciId,
        string rol)
    {
        var appointment = await erisimServisi.ErisimliRandevular(kullaniciId, rol)
            .Include(item => item.Veteriner)
            .FirstOrDefaultAsync(item =>
                item.Id == randevuId && item.Durum == RandevuDurumu.Tamamlandi);
        if (appointment is null
            || (rol != KullaniciRolleri.Admin
                && (rol != KullaniciRolleri.Veteriner
                    || appointment.Veteriner.UygulamaKullanicisiId != kullaniciId)))
        {
            return false;
        }

        appointment.MuayeneNotu = muayeneNotu?.Trim();
        await dbContext.SaveChangesAsync();
        return true;
    }

    // Id ile randevuyu siler; kayıt yoksa açıklayıcı hata fırlatır.
    public async Task SilAsync(int id)
    {
        var randevu = await dbContext.Randevular.FirstOrDefaultAsync(item => item.Id == id)
            ?? throw new InvalidOperationException("Randevu bulunamadı.");
        dbContext.Randevular.Remove(randevu);
        await dbContext.SaveChangesAsync();
    }

    // Liste ve detay sorgularında randevuya bağlı bilgileri de yükler.
    private static IQueryable<Randevu> RandevuSorgusu(IQueryable<Randevu> query) =>
        query.AsNoTracking()
            .Include(item => item.EvcilHayvan)
                .ThenInclude(item => item.Sahip)
            .Include(item => item.Veteriner)
            .Include(item => item.Hizmet);

    // Bitiş zamanı geçmiş onaylı randevuları tamamlandı durumuna alıp değişiklikleri kaydeder.
    public async Task GecmisOnayliRandevulariTamamlaAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        // Yalnızca zamanı geçmiş ve hâlâ onaylı olanları çekerek gereksiz kayıtları işlemiyoruz.
        var overdueAppointments = await dbContext.Randevular
            .Where(item => item.Durum == RandevuDurumu.Onaylandi && item.BitisZamani <= now)
            .ToListAsync(cancellationToken);
        if (overdueAppointments.Count == 0)
        {
            return;
        }

        foreach (var appointment in overdueAppointments)
        {
            appointment.Durum = RandevuDurumu.Tamamlandi;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
