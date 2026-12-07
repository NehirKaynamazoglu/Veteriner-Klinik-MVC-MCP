# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210106
- **Adı Soyadı:** Nehir Kaynamazoğlu
- **Ders Grubu:** 1-A
- **GitHub:** [Veteriner-Klinik-MVC-MCP](https://github.com/NehirKaynamazoglu/Veteriner-Klinik-MVC-MCP.git)

ASP.NET Core MVC (.NET 10) ve PostgreSQL kullanılarak geliştirilen veteriner kliniği randevu ve hasta takip uygulaması.

## Teknolojiler

- ASP.NET Core MVC / .NET 10
- Entity Framework Core için Npgsql PostgreSQL sağlayıcısı
- ASP.NET Core Identity (Admin, Veteriner ve Uye rolleri)
- Bootstrap 5

## Geliştirme ortamı

1. PostgreSQL sunucusunu başlatın. `VeterinerKlinikDb` veritabanı, migration uygulanırken oluşturulur.
2. Bağlantı bilgisini gizli tutmak için proje dizininde User Secrets kullanın:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VeterinerKlinikDb;Username=postgres;Password=<parolaniz>" --project VeterinerKlinik.Web
   ```

3. Migration'ı uygulayın ve seed demo hesapları için parolayı User Secrets'ta belirleyin. Parola en az 8 karakter olmalı ve en az bir büyük harf, küçük harf ve rakam içermelidir:

   ```powershell
   dotnet ef database update --project VeterinerKlinik.Web
   dotnet user-secrets set "SeedAyarlari:VarsayilanParola" "<guvenli-demo-parolasi>" --project VeterinerKlinik.Web
   dotnet run --project VeterinerKlinik.Web
   ```

Uygulama başlangıcında roller, demo hesapları, klinik, hizmetler, veteriner, müsaitlikler, örnek evcil hayvan, aşı kaydı ve randevu idempotent olarak eklenir. `SeedAyarlari:VarsayilanParola` tanımlı değilse yeni demo kullanıcılarının oluşturulması atlanır; demo hesapları henüz yoksa onlara bağlı örnek kayıtlar da sonraki başlangıca bırakılır. Roller ve klinik/hizmet bilgileri yine eklenir, açıklayıcı bir günlük mesajı yazılır.

Demo hesapları: `admin@veterinerklinik.local`, `veteriner@veterinerklinik.local` ve `uye@veterinerklinik.local`. Hesap parolası kaynak kodunda veya `appsettings.json` içinde tutulmaz.

`appsettings.json` içindeki bağlantı örneği parola içermez; gerçek bağlantı bilgileri kaynak koduna eklenmemelidir. Kayıt formu alan adı kısıtlaması uygulamaz; standart e-posta adresleri kullanılabilir.
