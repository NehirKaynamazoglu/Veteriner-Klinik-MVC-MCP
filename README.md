# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210106
- **Adı Soyadı:** Nehir Kaynamazoğlu
- **Ders Grubu:** 1-A
- **GitHub:** [Veteriner-Klinik-MVC-MCP](https://github.com/NehirKaynamazoglu/Veteriner-Klinik-MVC-MCP.git)

ASP.NET Core MVC (.NET 10) ve PostgreSQL kullanılarak geliştirilen veteriner kliniği randevu ve hasta takip uygulaması.

## Teknolojiler

- ASP.NET Core MVC / .NET 10
- Entity Framework Core için Npgsql PostgreSQL sağlayıcısı
- Bootstrap 5

## Geliştirme ortamı

1. PostgreSQL üzerinde `veteriner_klinik` veritabanını oluşturun.
2. Bağlantı bilgisini gizli tutmak için proje dizininde User Secrets kullanın:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=veteriner_klinik;Username=postgres;Password=<parolaniz>"
   ```

3. Uygulamayı başlatın:

   ```powershell
   dotnet run --project VeterinerKlinik.Web
   ```

`appsettings.json` içindeki bağlantı örneği parola içermez; gerçek bağlantı bilgileri kaynak koduna eklenmemelidir.
