using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Data;

public static class SeedVerisi
{
    private const string KlinikAdi = "Veteriner Klinik Merkezi";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SeedVerisi");

        foreach (var roleName in new[] { KullaniciRolleri.Admin, KullaniciRolleri.Veteriner, KullaniciRolleri.Uye })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"'{roleName}' rolü oluşturulamadı: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
                }
            }
        }

        var defaultPassword = configuration["SeedAyarlari:VarsayilanParola"];
        if (string.IsNullOrWhiteSpace(defaultPassword))
        {
            logger.LogWarning(
                "SeedAyarlari:VarsayilanParola ayarlanmamış. Demo kullanıcılarının oluşturulması atlandı; roller ve klinik/hizmet verileri seed edilecek.");
        }

        var admin = await GetOrCreateUserAsync(
            userManager, "admin@veterinerklinik.local", "Sistem", "Yöneticisi", KullaniciRolleri.Admin, defaultPassword);
        var veterinarianUser = await GetOrCreateUserAsync(
            userManager, "veteriner@veterinerklinik.local", "Ayşe", "Demir", KullaniciRolleri.Veteriner, defaultPassword);
        var member = await GetOrCreateUserAsync(
            userManager, "uye@veterinerklinik.local", "Deniz", "Yılmaz", KullaniciRolleri.Uye, defaultPassword);

        var clinic = await dbContext.Klinikler.SingleOrDefaultAsync(item => item.Ad == KlinikAdi);
        if (clinic is null)
        {
            clinic = new Klinik
            {
                Ad = KlinikAdi,
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0),
                AktifMi = true
            };
            dbContext.Klinikler.Add(clinic);
            await dbContext.SaveChangesAsync();
        }

        var hizmetler = new[]
        {
            new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel sağlık kontrolü ve muayene.", SureDakika = 30, Ucret = 750m },
            new Hizmet { Ad = "Aşılama", Aciklama = "Yaşa ve sağlık planına uygun aşı uygulaması.", SureDakika = 20, Ucret = 500m },
            new Hizmet { Ad = "Kontrol Muayenesi", Aciklama = "Tedavi veya işlem sonrası takip muayenesi.", SureDakika = 20, Ucret = 400m }
        };

        foreach (var hizmet in hizmetler)
        {
            if (!await dbContext.Hizmetler.AnyAsync(item => item.Ad == hizmet.Ad))
            {
                dbContext.Hizmetler.Add(hizmet);
            }
        }

        await dbContext.SaveChangesAsync();

        if (admin is null || veterinarianUser is null || member is null)
        {
            logger.LogInformation(
                "Başlangıç klinik ve hizmet verileri hazır. Veteriner profili, evcil hayvan, aşı ve randevu kayıtları demo hesapları hazır olduğunda eklenecek.");
            return;
        }

        var veterinarian = await dbContext.Veterinerler
            .SingleOrDefaultAsync(item => item.UygulamaKullanicisiId == veterinarianUser.Id);
        if (veterinarian is null)
        {
            veterinarian = new Veteriner
            {
                AdSoyad = $"{veterinarianUser.Ad} {veterinarianUser.Soyad}",
                UzmanlikAlani = "Küçük Hayvan Sağlığı",
                Biyografi = "Küçük hayvanların koruyucu sağlık ve genel muayene hizmetleri.",
                KlinikId = clinic.Id,
                UygulamaKullanicisiId = veterinarianUser.Id,
                AktifMi = true
            };
            dbContext.Veterinerler.Add(veterinarian);
            await dbContext.SaveChangesAsync();
        }

        var genelMuayene = await dbContext.Hizmetler.SingleAsync(item => item.Ad == "Genel Muayene");
        if (!await dbContext.VeterinerHizmetler.AnyAsync(
                item => item.VeterinerId == veterinarian.Id && item.HizmetId == genelMuayene.Id))
        {
            dbContext.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = veterinarian.Id,
                HizmetId = genelMuayene.Id
            });
        }

        foreach (var (day, start, end) in new[]
                 {
                     (DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(13, 0)),
                     (DayOfWeek.Wednesday, new TimeOnly(13, 0), new TimeOnly(18, 0)),
                     (DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(17, 0))
                 })
        {
            if (!await dbContext.VeterinerMusaitlikleri.AnyAsync(
                    item => item.VeterinerId == veterinarian.Id
                        && item.Gun == day
                        && item.BaslangicSaati == start
                        && item.BitisSaati == end))
            {
                dbContext.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
                {
                    VeterinerId = veterinarian.Id,
                    Gun = day,
                    BaslangicSaati = start,
                    BitisSaati = end,
                    AktifMi = true
                });
            }
        }

        var pet = await dbContext.EvcilHayvanlar.SingleOrDefaultAsync(
            item => item.SahipId == member.Id && item.Ad == "Misket");
        if (pet is null)
        {
            pet = new EvcilHayvan
            {
                SahipId = member.Id,
                Ad = "Misket",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = new DateOnly(2022, 4, 12),
                Kilo = 4.25m,
                Cinsiyet = "Dişi",
                Notlar = "Demo hasta kaydı."
            };
            dbContext.EvcilHayvanlar.Add(pet);
            await dbContext.SaveChangesAsync();
        }

        if (!await dbContext.AsiKayitlari.AnyAsync(
                item => item.EvcilHayvanId == pet.Id && item.AsiAdi == "Karma aşı"))
        {
            dbContext.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = pet.Id,
                AsiAdi = "Karma aşı",
                UygulamaTarihi = new DateOnly(2026, 11, 15),
                SonrakiDozTarihi = new DateOnly(2027, 11, 15),
                VeterinerId = veterinarian.Id,
                Not = "Örnek aşı kaydı."
            });
        }

        var appointmentStart = new DateTime(2027, 1, 5, 10, 0, 0, DateTimeKind.Utc);
        if (!await dbContext.Randevular.AnyAsync(
                item => item.EvcilHayvanId == pet.Id
                    && item.VeterinerId == veterinarian.Id
                    && item.HizmetId == genelMuayene.Id
                    && item.Sikayet == "Yıllık genel kontrol"))
        {
            dbContext.Randevular.Add(new Randevu
            {
                EvcilHayvanId = pet.Id,
                VeterinerId = veterinarian.Id,
                HizmetId = genelMuayene.Id,
                BaslangicZamani = appointmentStart,
                BitisZamani = appointmentStart.AddMinutes(genelMuayene.SureDakika),
                Ucret = genelMuayene.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                Sikayet = "Yıllık genel kontrol"
            });
        }

        await dbContext.SaveChangesAsync();
        logger.LogInformation(
            "Başlangıç verileri tamamlandı: {RoleCount} rol, {ClinicName} kliniği, {ServiceCount} hizmet ve demo hasta/randevu kayıtları hazır.",
            3,
            clinic.Ad,
            hizmetler.Length);
    }

    private static async Task<UygulamaKullanicisi?> GetOrCreateUserAsync(
        UserManager<UygulamaKullanicisi> userManager,
        string email,
        string firstName,
        string lastName,
        string role,
        string? defaultPassword)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null && !string.IsNullOrWhiteSpace(defaultPassword))
        {
            user = new UygulamaKullanicisi
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Ad = firstName,
                Soyad = lastName
            };
            var createResult = await userManager.CreateAsync(user, defaultPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"'{email}' demo hesabı oluşturulamadı: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
            }
        }

        if (user is null)
        {
            return null;
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"'{email}' hesabına '{role}' rolü atanamadı: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
            }
        }

        return user;
    }
}
