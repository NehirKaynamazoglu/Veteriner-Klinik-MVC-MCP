using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Data;

public static class SeedVerisi
{
    private const string KlinikAdi = "Veteriner Klinik Merkezi";

    // Uygulama açılırken gerekli rollerle örnek klinik, hesap ve kayıtları oluşturur; zaten olan verileri günceller.
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var environment = services.GetRequiredService<IWebHostEnvironment>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SeedVerisi");
        var password = configuration["SeedAyarlari:VarsayilanParola"];
        const string studentAdminEmail = "b241210106@sakarya.edu.tr";
        const string studentAdminPassword = "sau";
        var imagesDirectory = Path.Combine(
            environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "images");

        foreach (var roleName in new[] { KullaniciRolleri.Admin, KullaniciRolleri.Veteriner, KullaniciRolleri.Uye })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                EnsureSucceeded(result, $"'{roleName}' rolü oluşturulamadı.");
            }
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "SeedAyarlari:VarsayilanParola ayarlanmamış. Olmayan seed kullanıcıları oluşturulmayacak; mevcut hesaplar ve klinik verileri güncellenmeye devam edecek.");
        }
        var clinic = await GetOrCreateClinicAsync(dbContext);
        var servicesByName = await SeedServicesAsync(dbContext);

        await UpsertUserAsync(userManager, password, "admin@veterinerklinik.local", "Sistem", "Yöneticisi",
            null, KullaniciRolleri.Admin);
        var demoVetUser = await UpsertUserAsync(userManager, password, "veteriner@veterinerklinik.local",
            "Ayşe", "Demir", null, KullaniciRolleri.Veteriner);
        var demoMember = await UpsertUserAsync(userManager, password, "uye@veterinerklinik.local",
            "Deniz", "Yılmaz", null, KullaniciRolleri.Uye);

        var admin = await UpsertUserAsync(userManager, password, "nehirkaynamazoglu@gmail.com",
            "Nehir", "Kaynamazoğlu", "0532 100 10 01", KullaniciRolleri.Admin);
        await UpsertUserAsync(userManager, studentAdminPassword, studentAdminEmail,
            "Nehir", "Kaynamazoğlu", null, KullaniciRolleri.Admin,
            setPasswordExactly: true);

        var veterinarianSeeds = new[]
        {
            new VeterinerTohum(
                "husna.okatan@veterinerklinik.com", "Hüsna", "Okatan", "0532 201 11 01",
                "İç Hastalıkları ve Genel Muayene", "İç hastalıkları ve genel muayene alanında hizmet verir.",
                ["Genel Muayene", "Kontrol Muayenesi", "Dermatoloji"]),
            new VeterinerTohum(
                "metehan.alacam@veterinerklinik.com", "Metehan", "Alaçam", "0532 201 11 02",
                "Cerrahi ve Ortopedi", "Cerrahi ve ortopedi alanında hizmet verir.",
                ["Cerrahi Müdahale", "Diş Sağlığı", "Genel Muayene"]),
            new VeterinerTohum(
                "ilayda.kesti@veterinerklinik.com", "İlayda Hazal", "Kesti", "0532 201 11 03",
                "Aşılama ve Koruyucu Hekimlik", "Aşılama ve koruyucu hekimlik alanında hizmet verir.",
                ["Aşılama", "Kontrol Muayenesi", "Genel Muayene"]),
            new VeterinerTohum(
                "mirsad.gultas@veterinerklinik.com", "Mirsad", "Gültaş", "0532 201 11 04",
                "Diş Sağlığı ve Dermatoloji", "Diş sağlığı ve dermatoloji alanında hizmet verir.",
                ["Diş Sağlığı", "Dermatoloji", "Genel Muayene"])
        };

        var veterinarians = new List<Veteriner>();
        if (demoVetUser is not null)
        {
            var demoVet = await UpsertVeterinarianAsync(
                dbContext, demoVetUser, clinic.Id, "Küçük Hayvan Sağlığı",
                "Koruyucu sağlık ve genel muayene hizmetleri.");
            veterinarians.Add(demoVet);
            await AddVeterinarianServicesAsync(dbContext, demoVet, ["Genel Muayene"], servicesByName);
            await EnsureAvailabilityAsync(dbContext, demoVet.Id);
        }

        foreach (var seed in veterinarianSeeds)
        {
            var user = await UpsertUserAsync(userManager, password, seed.Email, seed.FirstName, seed.LastName,
                seed.Phone, KullaniciRolleri.Veteriner);
            if (user is null)
            {
                continue;
            }

            var veterinarian = await UpsertVeterinarianAsync(
                dbContext, user, clinic.Id, seed.Specialty, seed.Biography);
            veterinarians.Add(veterinarian);
            await AddVeterinarianServicesAsync(dbContext, veterinarian, seed.ServiceNames, servicesByName);
            await EnsureAvailabilityAsync(dbContext, veterinarian.Id);
        }

        var customerSeeds = new[]
        {
            new MusteriTohum("asiyenur.ulubas@gmail.com", "Asiyenur", "Ulubaş", "0535 301 21 01",
                [new HayvanTohum("Pamuk", "Kedi", "Scottish Fold", "Dişi", new DateOnly(2024, 5, 10), 4.1m)]),
            new MusteriTohum("halime.bilge@gmail.com", "Halime", "Bilge", "0535 301 21 02",
                [new HayvanTohum("Karabaş", "Köpek", "Golden Retriever", "Erkek", new DateOnly(2023, 3, 15), 28.5m)]),
            new MusteriTohum("zeliha.bicer@gmail.com", "Zeliha", "Biçer", "0535 301 21 03",
                [new HayvanTohum("Duman", "Kedi", "British Shorthair", "Erkek", new DateOnly(2025, 4, 20), 4.8m)]),
            new MusteriTohum("aysenur.karakoc@gmail.com", "Ayşenur", "Karakoç", "0535 301 21 04",
                [new HayvanTohum("Limon", "Kuş", "Muhabbet Kuşu", "Erkek", new DateOnly(2025, 8, 1), 0.04m)]),
            new MusteriTohum("elanur.kirikkale@gmail.com", "Elanur", "Kırıkkale", "0535 301 21 05",
                [
                    new HayvanTohum("Zeytin", "Kedi", "Tekir", "Dişi", new DateOnly(2022, 11, 12), 3.9m),
                    new HayvanTohum("Pati", "Köpek", "Pomeranian", "Dişi", new DateOnly(2024, 9, 5), 3.2m)
                ]),
            new MusteriTohum("ceren.saat@gmail.com", "Ceren", "Saat", "0535 301 21 06",
                [new HayvanTohum("Badem", "Köpek", "French Bulldog", "Erkek", new DateOnly(2024, 1, 18), 11.2m)]),
            new MusteriTohum("elifsena.sonmez@gmail.com", "Elif Sena", "Sönmez", "0535 301 21 07",
                [new HayvanTohum("Tarçın", "Kedi", "Van Kedisi", "Dişi", new DateOnly(2023, 7, 22), 4.4m)]),
            new MusteriTohum("enes.altintop@gmail.com", "Enes", "Altıntop", "0535 301 21 08",
                [new HayvanTohum("Fıstık", "Tavşan", "Hollanda Lop", "Erkek", new DateOnly(2025, 6, 14), 1.6m)])
        };

        var pets = new List<EvcilHayvan>();
        foreach (var seed in customerSeeds)
        {
            var user = await UpsertUserAsync(userManager, password, seed.Email, seed.FirstName, seed.LastName,
                seed.Phone, KullaniciRolleri.Uye);
            if (user is null)
            {
                continue;
            }

            foreach (var petSeed in seed.Pets)
            {
                pets.Add(await UpsertPetAsync(dbContext, user.Id, petSeed, imagesDirectory));
            }
        }

        if (demoMember is not null)
        {
            pets.Add(await UpsertPetAsync(dbContext, demoMember.Id,
                new HayvanTohum("Misket", "Kedi", "Tekir", "Dişi", new DateOnly(2022, 4, 12), 4.25m),
                imagesDirectory));
        }

        if (veterinarians.Count > 0 && pets.Count > 0)
        {
            await SeedVaccinesAsync(dbContext, pets, veterinarians);
            await SeedAppointmentsAsync(dbContext, pets, veterinarians);
        }
        else
        {
            logger.LogInformation("Demo hayvan, aşı ve randevu kayıtları için kullanılabilir kullanıcı/veteriner bulunamadı.");
        }

        await dbContext.SaveChangesAsync();
        var userCount = await userManager.Users.CountAsync();
        var vaccineCount = await dbContext.AsiKayitlari.CountAsync();
        var appointmentCount = await dbContext.Randevular.CountAsync();
        logger.LogInformation(
            "Seed tamamlandı: Klinik {ClinicName}; {UserCount} kullanıcı; {ServiceCount} hizmet; {VeterinarianCount} veteriner; {PetCount} evcil hayvan; {VaccineCount} aşı ve {AppointmentCount} randevu kaydı hazır.",
            clinic.Ad, userCount, servicesByName.Count, veterinarians.Count, pets.Count, vaccineCount, appointmentCount);
    }

    // Sabit örnek kliniği arar; yoksa başlangıç bilgileriyle ekleyip kaydı döndürür.
    private static async Task<Klinik> GetOrCreateClinicAsync(AppDbContext dbContext)
    {
        var clinic = await dbContext.Klinikler.SingleOrDefaultAsync(item => item.Ad == KlinikAdi);
        if (clinic is not null)
        {
            return clinic;
        }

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
        return clinic;
    }

    // Örnek hizmetleri eksikse ekler ve sonrasında isimlerine göre bulunabilecek şekilde döndürür.
    private static async Task<Dictionary<string, Hizmet>> SeedServicesAsync(AppDbContext dbContext)
    {
        var seeds = new[]
        {
            new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel sağlık kontrolü ve muayene.", SureDakika = 30, Ucret = 750m },
            new Hizmet { Ad = "Aşılama", Aciklama = "Yaşa ve sağlık planına uygun aşı uygulaması.", SureDakika = 20, Ucret = 500m },
            new Hizmet { Ad = "Kontrol Muayenesi", Aciklama = "Tedavi veya işlem sonrası takip muayenesi.", SureDakika = 20, Ucret = 400m },
            new Hizmet { Ad = "Cerrahi Müdahale", Aciklama = "Veteriner değerlendirmesi sonrası cerrahi işlem.", SureDakika = 60, Ucret = 2500m },
            new Hizmet { Ad = "Diş Sağlığı", Aciklama = "Ağız ve diş sağlığı muayenesi.", SureDakika = 40, Ucret = 1200m },
            new Hizmet { Ad = "Dermatoloji", Aciklama = "Deri ve tüy sağlığı muayenesi.", SureDakika = 40, Ucret = 1000m }
        };

        foreach (var seed in seeds)
        {
            if (!await dbContext.Hizmetler.AnyAsync(item => item.Ad == seed.Ad))
            {
                dbContext.Hizmetler.Add(seed);
            }
        }

        await dbContext.SaveChangesAsync();
        return await dbContext.Hizmetler.ToDictionaryAsync(item => item.Ad);
    }

    // E-posta ile hesabı bulur, gerekirse oluşturur ve istenen rolü atar; parola yoksa yeni hesap açmaz.
    private static async Task<UygulamaKullanicisi?> UpsertUserAsync(
        UserManager<UygulamaKullanicisi> userManager,
        string? password,
        string email,
        string firstName,
        string lastName,
        string? phone,
        string role,
        bool setPasswordExactly = false)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            if (!setPasswordExactly && string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            user = new UygulamaKullanicisi
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Ad = firstName,
                Soyad = lastName,
                PhoneNumber = phone
            };
            var createResult = setPasswordExactly
                ? await userManager.CreateAsync(user)
                : await userManager.CreateAsync(user, password!);
            EnsureSucceeded(createResult, $"'{email}' seed hesabı oluşturulamadı.");
            if (setPasswordExactly)
            {
                user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password!);
                var passwordResult = await userManager.UpdateAsync(user);
                EnsureSucceeded(passwordResult, $"'{email}' seed hesabının parolası belirlenemedi.");
            }
        }
        else
        {
            var userChanged = user.Ad != firstName
                || user.Soyad != lastName
                || (phone is not null && user.PhoneNumber != phone);
            user.Ad = firstName;
            user.Soyad = lastName;
            if (phone is not null)
            {
                user.PhoneNumber = phone;
            }

            if (userChanged)
            {
                var updateResult = await userManager.UpdateAsync(user);
                EnsureSucceeded(updateResult, $"'{email}' seed hesabı güncellenemedi.");
            }

            if (setPasswordExactly)
            {
                user.PasswordHash = userManager.PasswordHasher.HashPassword(user, password!);
                var passwordResult = await userManager.UpdateAsync(user);
                EnsureSucceeded(passwordResult, $"'{email}' seed hesabının parolası güncellenemedi.");
            }
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        foreach (var currentRole in currentRoles.Where(item => item != role))
        {
            var removeResult = await userManager.RemoveFromRoleAsync(user, currentRole);
            EnsureSucceeded(removeResult, $"'{email}' hesabından '{currentRole}' rolü kaldırılamadı.");
        }

        if (!currentRoles.Contains(role, StringComparer.Ordinal))
        {
            var addResult = await userManager.AddToRoleAsync(user, role);
            EnsureSucceeded(addResult, $"'{email}' hesabına '{role}' rolü atanamadı.");
        }

        return user;
    }

    // Kullanıcı hesabına bağlı veteriner profilini ekler veya örnek bilgilerle günceller.
    private static async Task<Veteriner> UpsertVeterinarianAsync(
        AppDbContext dbContext,
        UygulamaKullanicisi user,
        int clinicId,
        string specialty,
        string biography)
    {
        var veterinarian = await dbContext.Veterinerler
            .SingleOrDefaultAsync(item => item.UygulamaKullanicisiId == user.Id);
        if (veterinarian is null)
        {
            veterinarian = new Veteriner { UygulamaKullanicisiId = user.Id };
            dbContext.Veterinerler.Add(veterinarian);
        }

        veterinarian.AdSoyad = $"{user.Ad} {user.Soyad}";
        veterinarian.UzmanlikAlani = specialty;
        veterinarian.Biyografi = biography;
        veterinarian.KlinikId = clinicId;
        veterinarian.AktifMi = true;
        await dbContext.SaveChangesAsync();
        return veterinarian;
    }

    // Örnek veterinerin sunduğu hizmet bağlantılarını eksik olanlar için ekler.
    private static async Task AddVeterinarianServicesAsync(
        AppDbContext dbContext,
        Veteriner veterinarian,
        IEnumerable<string> serviceNames,
        IReadOnlyDictionary<string, Hizmet> services)
    {
        foreach (var name in serviceNames)
        {
            var service = services[name];
            if (!await dbContext.VeterinerHizmetler.AnyAsync(item =>
                    item.VeterinerId == veterinarian.Id && item.HizmetId == service.Id))
            {
                dbContext.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veterinarian.Id,
                    HizmetId = service.Id
                });
            }
        }

        await dbContext.SaveChangesAsync();
    }

    // Eski demo saatlerini kapatır ve örnek veteriner için standart/ nöbetçi çalışma saatlerini hazırlar.
    private static async Task EnsureAvailabilityAsync(AppDbContext dbContext, int veterinarianId)
    {
        var oldDemoHours = new[]
        {
            (DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(13, 0)),
            (DayOfWeek.Wednesday, new TimeOnly(13, 0), new TimeOnly(18, 0)),
            (DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(17, 0))
        };
        foreach (var (day, start, end) in oldDemoHours)
        {
            var oldAvailability = await dbContext.VeterinerMusaitlikleri.FirstOrDefaultAsync(item =>
                item.VeterinerId == veterinarianId
                && item.Gun == day
                && item.BaslangicSaati == start
                && item.BitisSaati == end
                && !item.NobetciMi
                && item.AktifMi);
            if (oldAvailability is not null)
            {
                oldAvailability.AktifMi = false;
            }
        }

        foreach (var day in new[]
                 {
                     DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                     DayOfWeek.Thursday, DayOfWeek.Friday
                 })
        {
            await UpsertAvailabilityAsync(
                dbContext, veterinarianId, day, new TimeOnly(9, 0), new TimeOnly(18, 0), onCall: false);
        }

        await UpsertAvailabilityAsync(
            dbContext, veterinarianId, DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(22, 0), onCall: true);
        await UpsertAvailabilityAsync(
            dbContext, veterinarianId, DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(13, 0), onCall: true);
    }

    // Aynı gün ve saat aralığı daha önce eklenmişse aktifleştirir, yoksa yeni müsaitlik oluşturur.
    private static async Task UpsertAvailabilityAsync(
        AppDbContext dbContext,
        int veterinarianId,
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end,
        bool onCall)
    {
        var availability = await dbContext.VeterinerMusaitlikleri.FirstOrDefaultAsync(item =>
            item.VeterinerId == veterinarianId
            && item.Gun == day
            && item.BaslangicSaati == start
            && item.BitisSaati == end
            && item.NobetciMi == onCall);
        if (availability is null)
        {
            dbContext.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
            {
                VeterinerId = veterinarianId,
                Gun = day,
                BaslangicSaati = start,
                BitisSaati = end,
                NobetciMi = onCall,
                AktifMi = true
            });
        }
        else
        {
            availability.AktifMi = true;
        }
    }

    // Örnek hayvanı sahibine göre bulup günceller; dosyası geçerli fotoğraf varsa yolunu kaydeder.
    private static async Task<EvcilHayvan> UpsertPetAsync(
        AppDbContext dbContext,
        string ownerId,
        HayvanTohum seed,
        string imagesDirectory)
    {
        var pet = await dbContext.EvcilHayvanlar.SingleOrDefaultAsync(
            item => item.SahipId == ownerId && item.Ad == seed.Name);
        if (pet is null)
        {
            pet = new EvcilHayvan { SahipId = ownerId, Ad = seed.Name };
            dbContext.EvcilHayvanlar.Add(pet);
        }

        pet.Tur = seed.Species;
        pet.Irk = seed.Breed;
        pet.Cinsiyet = seed.Sex;
        pet.DogumTarihi = seed.BirthDate;
        pet.Kilo = seed.Weight;
        var photoName = seed.Name switch
        {
            "Badem" => "badem-french-bulldog.webp",
            "Duman" => "duman-british.avif",
            "Fıstık" => "fistik-tavsan.avif",
            "Karabaş" or "Pati" => "kopek-genel.avif",
            "Limon" => "limon-kus.jpg",
            "Misket" or "Zeytin" => "tekir-kedi.png",
            "Tarçın" => "van-kedisi.png",
            _ => null
        };
        if (photoName is not null)
        {
            var imagePath = Path.Combine(imagesDirectory, photoName);
            if (FotoDosyasiKurallari.MevcutDosyaGecerliMi(imagePath))
            {
                pet.FotoYolu = $"~/images/{photoName}";
            }
        }

        await dbContext.SaveChangesAsync();
        return pet;
    }

    // Hayvanlara tekrar oluşturmadan örnek aşı geçmişi ekler.
    private static async Task SeedVaccinesAsync(
        AppDbContext dbContext,
        IReadOnlyList<EvcilHayvan> pets,
        IReadOnlyList<Veteriner> veterinarians)
    {
        var vaccineNames = new[]
        {
            "Karma aşı", "Kuduz aşısı", "Karma aşı", "Kuş hastalıkları aşısı",
            "Kuduz aşısı", "Karma aşı", "Karma aşı", "Kuduz aşısı", "Karma aşı", "Kuduz aşısı"
        };

        for (var index = 0; index < pets.Count; index++)
        {
            var pet = pets[index];
            var name = vaccineNames[index % vaccineNames.Length];
            var vaccine = await dbContext.AsiKayitlari.FirstOrDefaultAsync(item =>
                item.EvcilHayvanId == pet.Id && item.AsiAdi == name);
            if (vaccine is null)
            {
                vaccine = new AsiKaydi { EvcilHayvanId = pet.Id, AsiAdi = name };
                dbContext.AsiKayitlari.Add(vaccine);
            }

            vaccine.UygulamaTarihi = new DateOnly(2026, 1, 10).AddDays(index * 7);
            vaccine.SonrakiDozTarihi = vaccine.UygulamaTarihi.AddYears(1);
            vaccine.VeterinerId = veterinarians[index % veterinarians.Count].Id;
            vaccine.Not = "Örnek aşı kaydı.";
        }

        await dbContext.SaveChangesAsync();
    }

    // Örnek hayvanlar ve veterinerler arasında henüz olmayan demo randevuları oluşturur.
    private static async Task SeedAppointmentsAsync(
        AppDbContext dbContext,
        IReadOnlyList<EvcilHayvan> pets,
        IReadOnlyList<Veteriner> veterinarians)
    {
        var statuses = new[]
        {
            RandevuDurumu.Beklemede, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi,
            RandevuDurumu.IptalEdildi, RandevuDurumu.Reddedildi, RandevuDurumu.Onaylandi,
            RandevuDurumu.Beklemede, RandevuDurumu.Tamamlandi, RandevuDurumu.Onaylandi,
            RandevuDurumu.Beklemede
        };

        for (var index = 0; index < pets.Count; index++)
        {
            var pet = pets[index];
            var veterinarian = veterinarians[index % veterinarians.Count];
            var offeredServices = await dbContext.VeterinerHizmetler
                .Where(item => item.VeterinerId == veterinarian.Id)
                .Select(item => item.Hizmet)
                .OrderBy(item => item.Id)
                .ToListAsync();
            var service = offeredServices[index % offeredServices.Count];
            var start = new DateTime(2027, 2, 1, 10, 0, 0, DateTimeKind.Utc)
                .AddDays(index / 5 * 7 + index % 5);
            var exists = await dbContext.Randevular.AnyAsync(item =>
                item.EvcilHayvanId == pet.Id
                && item.VeterinerId == veterinarian.Id
                && item.HizmetId == service.Id
                && item.BaslangicZamani == start);
            if (exists)
            {
                continue;
            }

            dbContext.Randevular.Add(new Randevu
            {
                EvcilHayvanId = pet.Id,
                VeterinerId = veterinarian.Id,
                HizmetId = service.Id,
                BaslangicZamani = start,
                BitisZamani = start.AddMinutes(service.SureDakika),
                Ucret = service.Ucret,
                Durum = statuses[index % statuses.Length],
                Sikayet = "Seed örnek randevusu."
            });
        }

        await dbContext.SaveChangesAsync();
    }

    // Kullanıcı/rol işlemi başarısız olursa Identity hata açıklamalarını içeren bir hata verir.
    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }

    // Seed sırasında oluşturulacak örnek veterinerin bilgilerini bir arada tutar.
    private sealed record VeterinerTohum(
        string Email,
        string FirstName,
        string LastName,
        string Phone,
        string Specialty,
        string Biography,
        string[] ServiceNames);

    // Örnek müşteri hesabı ve ona bağlı hayvan bilgilerini bir arada tutar.
    private sealed record MusteriTohum(
        string Email,
        string FirstName,
        string LastName,
        string Phone,
        HayvanTohum[] Pets);

    // Başlangıç verisinde kullanılacak bir hayvanın temel bilgilerini tutar.
    private sealed record HayvanTohum(
        string Name,
        string Species,
        string Breed,
        string Sex,
        DateOnly BirthDate,
        decimal Weight);
}
