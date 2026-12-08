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

Uygulama başlangıcında roller; `SeedAyarlari:VarsayilanParola` ile yeni hesaplar (mevcut hesapların parolaları değiştirilmeden); klinik ve hizmetler; veteriner profilleri, hizmet eşleşmeleri ve müsaitlikler; müşteri hesapları, evcil hayvanlar, aşılar ve farklı durumlardaki randevular idempotent olarak hazırlanır. Parola ayarı boşsa olmayan seed hesapları ve onlara bağlı örnek kayıtlar oluşturulmaz; mevcut hesaplar ve temel klinik/hizmet verileri işlenmeye devam eder.

Yönetici hesabı `nehirkaynamazoglu@gmail.com` adresiyle hazırlanır; ayrıca `admin@veterinerklinik.local`, `veteriner@veterinerklinik.local` ve `uye@veterinerklinik.local` demo hesapları bulunur. Seed veteriner ve müşteri hesapları da aynı gizli seed parolasını kullanır. Hesap parolası kaynak kodunda veya `appsettings.json` içinde tutulmaz.

`appsettings.json` içindeki bağlantı örneği parola içermez; gerçek bağlantı bilgileri kaynak koduna eklenmemelidir. Kayıt formu alan adı kısıtlaması uygulamaz; standart e-posta adresleri kullanılabilir.

## Gün 4: Klinik ve personel yönetimi

- Klinikler, hizmetler ve veterinerler için liste/detay ekranları herkese açıktır; ekleme ve düzenleme işlemleri yalnızca `Admin` rolüne açıktır.
- Veteriner profilleri mevcut `Veteriner` rolündeki kullanıcı hesaplarıyla ilişkilendirilir. Yönetici profilleri ve klinik bağlantılarını düzenler.
- Yönetici tüm veterinerlerin müsaitliklerini, veteriner ise yalnızca kendi müsaitlik kayıtlarını yönetebilir. Normal mesai saatleri klinik aralığındadır; nöbetçi saatleri bu aralığın dışında da tanımlanabilir. Aynı gün saat çakışmasına izin verilmez.
- Seed klinik verisinde normal çalışma saati 09:00-18:00 olarak tanımlanır; hafta içi normal mesaiye ek olarak nöbetçi saatleri eklenir.
- Randevu saat/çakışma, durum geçişi ve veteriner sahipliği kuralları `Services` katmanındaki scoped servislerde tutulur.
- `VeterinerMusaitlik.NobetciMi` alanı `20261207120113_NobetciMusaitlik` migration'ıyla eklenmiştir. Yeni bir veritabanına veya mevcut veritabanına uygulamak için proje kökünde `dotnet ef database update --project VeterinerKlinik.Web` komutunu çalıştırın.

## Kullanıcı, hasta ve randevu yönetimi

- `Admin`, kullanıcıların iletişim bilgilerini ve rolünü yönetebilir. Kullanıcı `Veteriner` rolüne alındığında aktif klinik ve uzmanlık bilgisiyle veteriner profili oluşturulur/güncellenir.
- `Admin` tüm evcil hayvanları ve aşı kayıtlarını; `Uye` yalnızca kendi hayvanlarını ve aşılarını görüp düzenleyebilir.
- `Admin` tüm randevuları yönetir; veteriner yalnızca kendisine atanan randevuları görüp izin verilen durum geçişlerini yapar; üye yalnızca kendi hayvanlarına randevu isteği açabilir ve kendi randevusunu iptal edebilir.
- Randevu oluşturma sırasında hayvan sahipliği, hizmet-veteriner eşleşmesi, müsaitlik ve saat çakışmaları servis katmanında doğrulanır.
