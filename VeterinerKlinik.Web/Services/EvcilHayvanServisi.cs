using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class EvcilHayvanServisi(
    AppDbContext dbContext,
    UserManager<UygulamaKullanicisi> userManager,
    IWebHostEnvironment environment) : IEvcilHayvanServisi
{
    public async Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(string? sahipId)
    {
        var pets = await dbContext.EvcilHayvanlar.AsNoTracking()
            .Include(item => item.Sahip)
            .Include(item => item.AsiKayitlari)
            .Where(item => sahipId == null || item.SahipId == sahipId)
            .OrderBy(item => item.Ad)
            .ToListAsync();

        foreach (var pet in pets)
        {
            pet.FotoYolu = GecerliFotoYolunuGetir(pet.FotoYolu);
        }

        return pets;
    }

    public async Task<EvcilHayvan?> HayvanGetirAsync(int id, string? sahipId)
    {
        var pet = await dbContext.EvcilHayvanlar.AsNoTracking()
            .Include(item => item.Sahip)
            .Include(item => item.AsiKayitlari)
                .ThenInclude(item => item.Veteriner)
            .FirstOrDefaultAsync(item => item.Id == id && (sahipId == null || item.SahipId == sahipId));
        if (pet is not null)
        {
            pet.FotoYolu = GecerliFotoYolunuGetir(pet.FotoYolu);
        }

        return pet;
    }

    public async Task<bool> HayvanKaydetAsync(EvcilHayvan hayvan, IFormFile? foto, string? sahipId)
    {
        var photoError = FotoDosyasiKurallari.YuklemeHatasi(foto);
        if (photoError is not null)
        {
            throw new InvalidDataException(photoError);
        }

        var ownerId = sahipId ?? hayvan.SahipId;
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
            var existing = await dbContext.EvcilHayvanlar.FirstOrDefaultAsync(item =>
                item.Id == hayvan.Id && (sahipId == null || item.SahipId == sahipId));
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

    public async Task SilAsync(int id, string? sahipId)
    {
        var hayvan = await dbContext.EvcilHayvanlar.FirstOrDefaultAsync(item =>
            item.Id == id && (sahipId == null || item.SahipId == sahipId))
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

    public async Task<IReadOnlyList<AsiKaydi>> AsilariListeleAsync(string? sahipId, int? evcilHayvanId = null) =>
        await dbContext.AsiKayitlari.AsNoTracking()
            .Include(item => item.EvcilHayvan)
                .ThenInclude(item => item.Sahip)
            .Include(item => item.Veteriner)
            .Where(item => (sahipId == null || item.EvcilHayvan.SahipId == sahipId)
                && (!evcilHayvanId.HasValue || item.EvcilHayvanId == evcilHayvanId))
            .OrderByDescending(item => item.UygulamaTarihi)
            .ToListAsync();

    public Task<AsiKaydi?> AsiGetirAsync(int id, string? sahipId) =>
        dbContext.AsiKayitlari.AsNoTracking()
            .Include(item => item.EvcilHayvan)
            .FirstOrDefaultAsync(item =>
                item.Id == id && (sahipId == null || item.EvcilHayvan.SahipId == sahipId));

    public async Task<bool> AsiKaydetAsync(AsiKaydi asi, string? sahipId)
    {
        var petExists = await dbContext.EvcilHayvanlar.AnyAsync(item =>
            item.Id == asi.EvcilHayvanId && (sahipId == null || item.SahipId == sahipId));
        var veterinarianExists = await dbContext.Veterinerler.AnyAsync(item =>
            item.Id == asi.VeterinerId && (sahipId == null || item.AktifMi));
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
                && (sahipId == null || item.EvcilHayvan.SahipId == sahipId));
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

    public async Task<IReadOnlyList<UygulamaKullanicisi>> UyeHesaplariniListeleAsync()
    {
        var members = await userManager.GetUsersInRoleAsync(KullaniciRolleri.Uye);
        return members.OrderBy(item => item.Ad).ThenBy(item => item.Soyad).ToList();
    }

    public async Task<IReadOnlyList<Veteriner>> AktifVeterinerleriListeleAsync() =>
        await dbContext.Veterinerler.AsNoTracking()
            .Where(item => item.AktifMi)
            .OrderBy(item => item.AdSoyad)
            .ToListAsync();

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

    private string ImagesDirectory =>
        Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "images");
}
