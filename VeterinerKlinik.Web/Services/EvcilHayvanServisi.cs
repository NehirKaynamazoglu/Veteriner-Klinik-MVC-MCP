using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class EvcilHayvanServisi(
    AppDbContext dbContext,
    UserManager<UygulamaKullanicisi> userManager,
    IWebHostEnvironment environment,
    IKullaniciVeriErisimiServisi erisimServisi) : IEvcilHayvanServisi
{
    // Kullanıcının rolüne göre erişebildiği hayvanları ve ilgili aşı bilgilerini getirir.
    // async/await veritabanı yanıtını beklerken uygulamanın başka isteklerle ilgilenmesine imkan verir.
    public async Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(string? kullaniciId, string rol)
    {
        var pets = await erisimServisi.ErisimliHayvanlar(kullaniciId, rol).AsNoTracking()
            .Include(item => item.Sahip)
            .Include(item => item.AsiKayitlari)
            .OrderBy(item => item.Ad)
            .ToListAsync();

        foreach (var pet in pets)
        {
            pet.FotoYolu = GecerliFotoYolunuGetir(pet.FotoYolu);
        }

        return pets;
    }

    // Arama ve sayfa bilgisiyle hayvanları veritabanından parça parça çeker; iptal işareti uzun sorguyu durdurabilir.
    public async Task<SayfaliListe<EvcilHayvan>> HayvanlariSayfalaAsync(
        string? kullaniciId, string rol, string? arama, int sayfa, CancellationToken cancellationToken = default)
    {
        IQueryable<EvcilHayvan> query = erisimServisi.ErisimliHayvanlar(kullaniciId, rol).AsNoTracking()
            .Include(item => item.Sahip)
            .Include(item => item.AsiKayitlari);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var pattern = SorguSayfalama.ILikeDeseni(arama);
            query = query.Where(item =>
                EF.Functions.ILike(item.Ad, pattern, "\\")
                || EF.Functions.ILike(item.Tur, pattern, "\\")
                || (item.Irk != null && EF.Functions.ILike(item.Irk, pattern, "\\"))
                || EF.Functions.ILike(item.Sahip.Ad, pattern, "\\")
                || EF.Functions.ILike(item.Sahip.Soyad, pattern, "\\"));
        }

        var result = await SorguSayfalama.SayfalaAsync(
            query.OrderBy(item => item.Ad), arama, sayfa, cancellationToken: cancellationToken);
        foreach (var pet in result.Kayitlar)
        {
            pet.FotoYolu = GecerliFotoYolunuGetir(pet.FotoYolu);
        }

        return result;
    }

    // Id ile erişilebilir hayvanı ve detay ekranında gereken ilişkili kayıtları getirir.
    public async Task<EvcilHayvan?> HayvanGetirAsync(int id, string? kullaniciId, string rol)
    {
        var pet = await erisimServisi.ErisimliHayvanlar(kullaniciId, rol).AsNoTracking()
            .Include(item => item.Sahip)
            .Include(item => item.AsiKayitlari)
                .ThenInclude(item => item.Veteriner)
            .FirstOrDefaultAsync(item => item.Id == id);
        if (pet is not null)
        {
            pet.FotoYolu = GecerliFotoYolunuGetir(pet.FotoYolu);
        }

        return pet;
    }

    // Hayvan bilgilerini ve isteğe bağlı fotoğrafı doğrulayıp ekler/günceller; erişim yoksa false döner.
    public async Task<bool> HayvanKaydetAsync(
        EvcilHayvan hayvan, IFormFile? foto, string? kullaniciId, string rol)
    {
        var photoError = FotoDosyasiKurallari.YuklemeHatasi(foto);
        if (photoError is not null)
        {
            throw new InvalidDataException(photoError);
        }

        var existing = hayvan.Id == 0
            ? null
            : await erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
                .FirstOrDefaultAsync(item => item.Id == hayvan.Id);
        if (hayvan.Id > 0 && existing is null)
        {
            return false;
        }

        if (rol == KullaniciRolleri.Veteriner && existing is null)
        {
            return false;
        }

        var ownerId = rol switch
        {
            KullaniciRolleri.Admin => hayvan.SahipId,
            KullaniciRolleri.Uye => kullaniciId,
            KullaniciRolleri.Veteriner => existing!.SahipId,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return false;
        }

        var owner = await userManager.FindByIdAsync(ownerId);
        if (owner is null || !await userManager.IsInRoleAsync(owner, KullaniciRolleri.Uye))
        {
            return false;
        }

        if (hayvan.Id == 0)
        {
            hayvan.SahipId = ownerId;
            dbContext.EvcilHayvanlar.Add(hayvan);
        }
        else
        {
            if (existing is null)
            {
                return false;
            }

            existing.SahipId = ownerId;
            existing.Ad = hayvan.Ad.Trim();
            existing.Tur = hayvan.Tur.Trim();
            existing.Irk = hayvan.Irk?.Trim();
            existing.Cinsiyet = hayvan.Cinsiyet?.Trim();
            existing.DogumTarihi = hayvan.DogumTarihi;
            existing.Kilo = hayvan.Kilo;
            existing.Notlar = hayvan.Notlar?.Trim();
            hayvan = existing;
        }

        // Kaydetme yarıda kalırsa bu geçici dosya yoluyla yüklenen resmi temizliyoruz.
        string? uploadedFilePath = null;
        var saved = false;
        try
        {
            if (foto is { Length: > 0 })
            {
                var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();
                var fileName = $"{Guid.NewGuid():N}{extension}";
                var imagesDirectory = ImagesDirectory;
                Directory.CreateDirectory(imagesDirectory);
                uploadedFilePath = Path.Combine(imagesDirectory, fileName);
                await using var stream = new FileStream(uploadedFilePath, FileMode.CreateNew, FileAccess.Write);
                await foto.CopyToAsync(stream);
                hayvan.FotoYolu = $"~/images/{fileName}";
            }

            await dbContext.SaveChangesAsync();
            saved = true;
        }
        finally
        {
            if (!saved && uploadedFilePath is not null && File.Exists(uploadedFilePath))
            {
                File.Delete(uploadedFilePath);
            }
        }

        return true;
    }

    // Yetkili kullanıcının hayvanını siler; bağlı aşı veya randevu varsa işlemi durdurur.
    public async Task SilAsync(int id, string? kullaniciId, string rol)
    {
        var hayvan = await erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
            .FirstOrDefaultAsync(item => item.Id == id)
            ?? throw new InvalidOperationException("Evcil hayvan bulunamadı veya bu kaydı silme yetkiniz yok.");
        if (await dbContext.Randevular.AnyAsync(item => item.EvcilHayvanId == id)
            || await dbContext.AsiKayitlari.AnyAsync(item => item.EvcilHayvanId == id))
        {
            throw new InvalidOperationException(
                "Bu hayvana bağlı randevu veya aşı kaydı bulunduğundan hayvan silinemez.");
        }

        dbContext.EvcilHayvanlar.Remove(hayvan);
        await dbContext.SaveChangesAsync();
    }

    // Erişilebilir hayvanların aşılarını arama ve sayfa filtresiyle listeler.
    public async Task<SayfaliListe<AsiKaydi>> AsilariSayfalaAsync(
        string? kullaniciId,
        string rol,
        int? evcilHayvanId,
        string? arama,
        int sayfa,
        CancellationToken cancellationToken = default)
    {
        var erisimliHayvanIdleri = erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
            .Select(item => item.Id);
        var query = dbContext.AsiKayitlari.AsNoTracking()
            .Include(item => item.EvcilHayvan)
                .ThenInclude(item => item.Sahip)
            .Include(item => item.Veteriner)
            .Where(item => erisimliHayvanIdleri.Contains(item.EvcilHayvanId)
                && (!evcilHayvanId.HasValue || item.EvcilHayvanId == evcilHayvanId.Value));
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var pattern = SorguSayfalama.ILikeDeseni(arama);
            query = query.Where(item =>
                EF.Functions.ILike(item.AsiAdi, pattern, "\\")
                || EF.Functions.ILike(item.EvcilHayvan.Ad, pattern, "\\")
                || EF.Functions.ILike(item.EvcilHayvan.Sahip.Ad, pattern, "\\")
                || EF.Functions.ILike(item.EvcilHayvan.Sahip.Soyad, pattern, "\\")
                || EF.Functions.ILike(item.Veteriner.AdSoyad, pattern, "\\"));
        }

        return await SorguSayfalama.SayfalaAsync(
            query.OrderByDescending(item => item.UygulamaTarihi),
            arama,
            sayfa,
            cancellationToken: cancellationToken);
    }

    // Aşı id'sini ve kullanıcının hayvana erişimini kontrol ederek tek kaydı getirir.
    public Task<AsiKaydi?> AsiGetirAsync(int id, string? kullaniciId, string rol) =>
        dbContext.AsiKayitlari.AsNoTracking()
            .Include(item => item.EvcilHayvan)
            .FirstOrDefaultAsync(item => item.Id == id
                && erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
                    .Any(hayvan => hayvan.Id == item.EvcilHayvanId));

    // Aşı kaydını, hayvan ve veteriner erişimini ve doz tarihlerini kontrol ederek kaydeder.
    public async Task<bool> AsiKaydetAsync(AsiKaydi asi, string? kullaniciId, string rol)
    {
        var petExists = await erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
            .AnyAsync(item => item.Id == asi.EvcilHayvanId);
        var veterinarianQuery = dbContext.Veterinerler.Where(item => item.AktifMi);
        if (rol == KullaniciRolleri.Veteriner)
        {
            veterinarianQuery = veterinarianQuery.Where(item =>
                item.UygulamaKullanicisiId == kullaniciId);
        }

        var veterinarianExists = await veterinarianQuery.AnyAsync(item => item.Id == asi.VeterinerId);
        if (!petExists || !veterinarianExists)
        {
            return false;
        }

        if (asi.UygulamaTarihi > DateOnly.FromDateTime(DateTime.Today)
            || (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi < asi.UygulamaTarihi))
        {
            return false;
        }

        if (asi.Id == 0)
        {
            dbContext.AsiKayitlari.Add(asi);
        }
        else
        {
            var existing = await dbContext.AsiKayitlari.FirstOrDefaultAsync(item =>
                item.Id == asi.Id
                && erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
                    .Any(hayvan => hayvan.Id == item.EvcilHayvanId));
            if (existing is null)
            {
                return false;
            }

            existing.EvcilHayvanId = asi.EvcilHayvanId;
            existing.VeterinerId = asi.VeterinerId;
            existing.AsiAdi = asi.AsiAdi.Trim();
            existing.UygulamaTarihi = asi.UygulamaTarihi;
            existing.SonrakiDozTarihi = asi.SonrakiDozTarihi;
            existing.Not = asi.Not?.Trim();
        }

        await dbContext.SaveChangesAsync();
        return true;
    }

    // Erişim kapsamındaki aşıyı siler; kayıt bulunamazsa veya erişim yoksa false verir.
    public async Task<bool> AsiSilAsync(int id, string? kullaniciId, string rol)
    {
        var vaccine = await dbContext.AsiKayitlari.FirstOrDefaultAsync(item =>
            item.Id == id
            && erisimServisi.ErisimliHayvanlar(kullaniciId, rol)
                .Any(hayvan => hayvan.Id == item.EvcilHayvanId));
        if (vaccine is null)
        {
            return false;
        }

        dbContext.AsiKayitlari.Remove(vaccine);
        await dbContext.SaveChangesAsync();
        return true;
    }

    // Aşı formundaki sahip seçimi için üye hesaplarını ada göre sıralayıp döndürür.
    public async Task<IReadOnlyList<UygulamaKullanicisi>> UyeHesaplariniListeleAsync()
    {
        var members = await userManager.GetUsersInRoleAsync(KullaniciRolleri.Uye);
        return members.OrderBy(item => item.Ad).ThenBy(item => item.Soyad).ToList();
    }

    // Aşı formunda seçilebilecek aktif veterinerleri, veteriner rolünde yalnızca kendisini gösterecek şekilde getirir.
    public async Task<IReadOnlyList<Veteriner>> AsiVeterinerleriniListeleAsync(string? kullaniciId, string rol)
    {
        var query = dbContext.Veterinerler.AsNoTracking().Where(item => item.AktifMi);
        if (rol == KullaniciRolleri.Veteriner)
        {
            query = query.Where(item => item.UygulamaKullanicisiId == kullaniciId);
        }

        return await query.OrderBy(item => item.AdSoyad).ToListAsync();
    }

    // Fotoğraf yolunun uygulamanın görsel klasöründe bulunduğunu ve dosyanın geçerli olduğunu kontrol eder.
    private string? GecerliFotoYolunuGetir(string? fotoYolu)
    {
        const string prefix = "~/images/";
        if (string.IsNullOrWhiteSpace(fotoYolu) || !fotoYolu.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var fileName = fotoYolu[prefix.Length..];
        if (string.IsNullOrWhiteSpace(fileName)
            || fileName != Path.GetFileName(fileName)
            || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return null;
        }

        var fullPath = Path.Combine(ImagesDirectory, fileName);
        return FotoDosyasiKurallari.MevcutDosyaGecerliMi(fullPath) ? fotoYolu : null;
    }

    // Fotoğrafların sunucu tarafında okunup yazıldığı klasörün tam yolunu üretir.
    private string ImagesDirectory =>
        Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "images");
}
