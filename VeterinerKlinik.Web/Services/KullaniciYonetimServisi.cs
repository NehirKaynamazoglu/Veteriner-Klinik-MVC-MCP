using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class KullaniciYonetimServisi(
    AppDbContext dbContext,
    UserManager<UygulamaKullanicisi> userManager,
    RoleManager<IdentityRole> roleManager) : IKullaniciYonetimServisi
{
    // Formdan gelebilecek rollerin uygulamada gerçekten desteklenenlerle sınırlı kalmasını sağlar.
    private static readonly string[] AllowedRoles =
    [
        KullaniciRolleri.Admin,
        KullaniciRolleri.Veteriner,
        KullaniciRolleri.Uye
    ];

    // Arama ve sayfa bilgisiyle kullanıcıları getirir; rol ve varsa veteriner profilini her sonuca ekler.
    public async Task<SayfaliListe<KullaniciYonetimKaydi>> SayfaliListeleAsync(
        string? arama, int sayfa, CancellationToken cancellationToken = default)
    {
        var query = userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var pattern = SorguSayfalama.ILikeDeseni(arama);
            query = query.Where(item =>
                EF.Functions.ILike(item.Ad, pattern, "\\")
                || EF.Functions.ILike(item.Soyad, pattern, "\\")
                || (item.Email != null && EF.Functions.ILike(item.Email, pattern, "\\")));
        }

        const int pageSize = 10;
        // Sayfalama için önce toplamı öğrenip geçerli sayfa aralığını belirliyoruz.
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        sayfa = Math.Clamp(sayfa, 1, totalPages);
        var users = await query.OrderBy(item => item.Ad).ThenBy(item => item.Soyad)
            .Skip((sayfa - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        var userIds = users.Select(item => item.Id).ToArray();
        var roleAssignments = await (
                from userRole in dbContext.UserRoles
                join role in dbContext.Roles on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new { userRole.UserId, role.Name })
            .ToListAsync(cancellationToken);
        var rolesByUser = roleAssignments
            .GroupBy(item => item.UserId)
            .ToDictionary(
                group => group.Key,
                group => string.Join(", ", group.Select(item => item.Name ?? string.Empty).OrderBy(name => name)));
        var veterinarians = await dbContext.Veterinerler.AsNoTracking()
            .Where(item => userIds.Contains(item.UygulamaKullanicisiId))
            .ToDictionaryAsync(item => item.UygulamaKullanicisiId, cancellationToken);
        var results = new List<KullaniciYonetimKaydi>(users.Count);
        foreach (var user in users)
        {
            veterinarians.TryGetValue(user.Id, out var veterinarian);
            results.Add(ToKayit(
                user,
                rolesByUser.GetValueOrDefault(user.Id, "Rol yok"),
                veterinarian));
        }

        return new SayfaliListe<KullaniciYonetimKaydi>(results, sayfa, pageSize, totalCount, arama);
    }

    // Kullanıcı id'sine göre hesabı, rolünü ve varsa veteriner profilini yönetim kaydı olarak döndürür.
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

    // Yeni hesabı oluşturur, rolünü atar ve veteriner rolündeyse profilini aynı işlem içinde ekler.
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

    // Hesap bilgilerini ve rolünü günceller; veteriner rolü seçilmişse bağlı profili de eşitler.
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

    // Kullanıcıyı siler; kendi hesabı, son yönetici veya bağlı kayıtlar varsa işlemi reddeder.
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

    // Identity hesabı ve veteriner profilini listede gösterilecek tek kayda dönüştürür.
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

    // Identity işlemi başarısızsa gelen açıklamaları kaybetmeden hata olarak yukarı taşır.
    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }

    // Rolün geçerli olduğunu; veteriner rolünde aktif klinik ve uzmanlık bilgisinin bulunduğunu kontrol eder.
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
