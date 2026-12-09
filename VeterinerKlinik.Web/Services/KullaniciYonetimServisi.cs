using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class KullaniciYonetimServisi(
    AppDbContext dbContext,
    UserManager<UygulamaKullanicisi> userManager,
    RoleManager<IdentityRole> roleManager) : IKullaniciYonetimServisi
{
    private static readonly string[] AllowedRoles =
    [
        KullaniciRolleri.Admin,
        KullaniciRolleri.Veteriner,
        KullaniciRolleri.Uye
    ];

    public async Task<IReadOnlyList<KullaniciYonetimKaydi>> ListeleAsync()
    {
        var users = await userManager.Users.AsNoTracking().OrderBy(item => item.Ad).ThenBy(item => item.Soyad).ToListAsync();
        var veterinarians = await dbContext.Veterinerler.AsNoTracking()
            .ToDictionaryAsync(item => item.UygulamaKullanicisiId);
        var results = new List<KullaniciYonetimKaydi>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            veterinarians.TryGetValue(user.Id, out var veterinarian);
            results.Add(ToKayit(
                user,
                roles.Count == 0 ? "Rol yok" : string.Join(", ", roles.OrderBy(item => item)),
                veterinarian));
        }

        return results;
    }

    public async Task<KullaniciYonetimKaydi?> GetirAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        var veterinarian = await dbContext.Veterinerler.AsNoTracking()
            .FirstOrDefaultAsync(item => item.UygulamaKullanicisiId == id);
        var role = roles.Contains(KullaniciRolleri.Admin) ? KullaniciRolleri.Admin
            : roles.Contains(KullaniciRolleri.Veteriner) ? KullaniciRolleri.Veteriner
            : KullaniciRolleri.Uye;
        return ToKayit(user, role, veterinarian);
    }

    public async Task OlusturAsync(
        string ad,
        string soyad,
        string eposta,
        string? telefon,
        string rol,
        string geciciParola,
        int? klinikId,
        string? uzmanlikAlani)
    {
        await RolVeVeterinerBilgileriniDogrulaAsync(rol, klinikId, uzmanlikAlani);

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var user = new UygulamaKullanicisi
        {
            Ad = ad.Trim(),
            Soyad = soyad.Trim(),
            Email = eposta.Trim(),
            UserName = eposta.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(telefon) ? null : telefon.Trim()
        };
        EnsureSucceeded(
            await userManager.CreateAsync(user, geciciParola),
            "Kullanıcı oluşturulamadı.");
        EnsureSucceeded(
            await userManager.AddToRoleAsync(user, rol),
            "Kullanıcı rolü atanamadı.");

        if (rol == KullaniciRolleri.Veteriner)
        {
            dbContext.Veterinerler.Add(new Veteriner
            {
                UygulamaKullanicisiId = user.Id,
                AdSoyad = $"{user.Ad} {user.Soyad}",
                UzmanlikAlani = uzmanlikAlani!.Trim(),
                KlinikId = klinikId!.Value,
                AktifMi = true
            });
            await dbContext.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }

    public async Task KaydetAsync(
        string id,
        string ad,
        string soyad,
        string eposta,
        string? telefon,
        string rol,
        int? klinikId,
        string? uzmanlikAlani)
    {
        await RolVeVeterinerBilgileriniDogrulaAsync(rol, klinikId, uzmanlikAlani);

        var user = await userManager.FindByIdAsync(id)
            ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        user.Ad = ad.Trim();
        user.Soyad = soyad.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(telefon) ? null : telefon.Trim();
        EnsureSucceeded(await userManager.SetEmailAsync(user, eposta.Trim()), "E-posta güncellenemedi.");
        EnsureSucceeded(await userManager.SetUserNameAsync(user, eposta.Trim()), "Kullanıcı adı güncellenemedi.");
        EnsureSucceeded(await userManager.UpdateAsync(user), "Kullanıcı bilgileri güncellenemedi.");

        var existingRoles = await userManager.GetRolesAsync(user);
        if (!existingRoles.Contains(rol, StringComparer.Ordinal))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(user, rol), "Kullanıcıya yeni rol atanamadı.");
        }

        foreach (var existingRole in existingRoles.Where(item => item != rol))
        {
            EnsureSucceeded(await userManager.RemoveFromRoleAsync(user, existingRole), "Eski kullanıcı rolü kaldırılamadı.");
        }

        var veterinarian = await dbContext.Veterinerler
            .FirstOrDefaultAsync(item => item.UygulamaKullanicisiId == user.Id);
        if (rol == KullaniciRolleri.Veteriner)
        {
            if (veterinarian is null)
            {
                veterinarian = new Veteriner { UygulamaKullanicisiId = user.Id };
                dbContext.Veterinerler.Add(veterinarian);
            }

            veterinarian.AdSoyad = $"{user.Ad} {user.Soyad}";
            veterinarian.UzmanlikAlani = uzmanlikAlani!.Trim();
            veterinarian.KlinikId = klinikId!.Value;
            veterinarian.AktifMi = true;
        }
        else if (veterinarian is not null)
        {
            veterinarian.AktifMi = false;
        }

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task SilAsync(string id, string aktifKullaniciId)
    {
        if (id == aktifKullaniciId)
        {
            throw new InvalidOperationException("Aktif oturumdaki yönetici hesabı silinemez.");
        }

        var user = await userManager.FindByIdAsync(id)
            ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");
        if (await userManager.IsInRoleAsync(user, KullaniciRolleri.Admin))
        {
            var admins = await userManager.GetUsersInRoleAsync(KullaniciRolleri.Admin);
            if (admins.Count <= 1)
            {
                throw new InvalidOperationException("Sistemdeki son yönetici hesabı silinemez.");
            }
        }

        if (await dbContext.EvcilHayvanlar.AnyAsync(item => item.SahipId == id)
            || await dbContext.Veterinerler.AnyAsync(item => item.UygulamaKullanicisiId == id))
        {
            throw new InvalidOperationException(
                "Bu kullanıcıya bağlı evcil hayvan veya veteriner profili bulunduğundan hesap silinemez.");
        }

        EnsureSucceeded(await userManager.DeleteAsync(user), "Kullanıcı silinemedi.");
    }

    private static KullaniciYonetimKaydi ToKayit(
        UygulamaKullanicisi user,
        string role,
        Veteriner? veterinarian) =>
        new(
            user.Id,
            user.Ad,
            user.Soyad,
            user.Email ?? string.Empty,
            user.PhoneNumber,
            role,
            veterinarian?.KlinikId,
            veterinarian?.UzmanlikAlani);

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }

    private async Task RolVeVeterinerBilgileriniDogrulaAsync(
        string rol,
        int? klinikId,
        string? uzmanlikAlani)
    {
        if (!AllowedRoles.Contains(rol, StringComparer.Ordinal) || !await roleManager.RoleExistsAsync(rol))
        {
            throw new InvalidOperationException("Geçerli bir kullanıcı rolü seçiniz.");
        }

        if (rol == KullaniciRolleri.Veteriner)
        {
            var validClinic = klinikId.HasValue
                && await dbContext.Klinikler.AnyAsync(item => item.Id == klinikId && item.AktifMi);
            if (!validClinic || string.IsNullOrWhiteSpace(uzmanlikAlani))
            {
                throw new InvalidOperationException("Veteriner rolü için aktif klinik ve uzmanlık alanı gereklidir.");
            }
        }
    }
}
