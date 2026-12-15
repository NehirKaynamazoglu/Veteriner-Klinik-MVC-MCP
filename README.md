# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210106
- **Adı Soyadı:** Nehir Kaynamazoğlu
- **Ders Grubu:** 1-A
- **GitHub:** [Veteriner-Klinik-MVC-MCP](https://github.com/NehirKaynamazoglu/Veteriner-Klinik-MVC-MCP.git)

ASP.NET Core MVC (.NET 10) ve PostgreSQL kullanılarak geliştirilen veteriner kliniği randevu ve hasta takip uygulaması.

## Teknolojiler

- ASP.NET Core MVC / .NET 10
- Entity Framework Core 10.0.16 ve Npgsql PostgreSQL sağlayıcısı 10.0.0
- ASP.NET Core Identity (Admin, Veteriner ve Uye rolleri)
- Yerleşik OpenAPI (`Microsoft.AspNetCore.OpenApi` 10.0.16)
- MCP Streamable HTTP (`ModelContextProtocol.AspNetCore` 2.4.1)
- Bootstrap 5

## Geliştirme ortamı

1. PostgreSQL sunucusunu başlatın. `VeterinerKlinikDb` veritabanı, migration uygulanırken oluşturulur.
2. Bağlantı bilgisini gizli tutmak için proje dizininde User Secrets kullanın:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VeterinerKlinikDb;Username=postgres;Password=<parolaniz>" --project VeterinerKlinik.Web
   ```

3. Migration'ları uygulayın; seed demo hesapları ve öğrenci Admin hesabı için parolaları User Secrets'ta belirleyin. Parolalar en az 8 karakter olmalı ve en az bir büyük harf, küçük harf ve rakam içermelidir:

   ```powershell
   dotnet ef database update --project VeterinerKlinik.Web
   dotnet user-secrets set "SeedAyarlari:VarsayilanParola" "<guvenli-demo-parolasi>" --project VeterinerKlinik.Web
   dotnet user-secrets set "SeedAyarlari:OgrenciAdminParolasi" "<guvenli-ogrenci-parolasi>" --project VeterinerKlinik.Web
   dotnet run --project VeterinerKlinik.Web
   ```

Mevcut hesapların parolaları seed sırasında değiştirilmez; parola kaynak koduna veya `appsettings.json` içine eklenmez.

Uygulama başlangıcında roller; `SeedAyarlari:VarsayilanParola` ile yeni hesaplar (mevcut hesapların parolaları değiştirilmeden); klinik ve hizmetler; veteriner profilleri, hizmet eşleşmeleri ve müsaitlikler; müşteri hesapları, evcil hayvanlar, aşılar ve farklı durumlardaki randevular idempotent olarak hazırlanır. Parola ayarı boşsa olmayan seed hesapları ve onlara bağlı örnek kayıtlar oluşturulmaz; mevcut hesaplar ve temel klinik/hizmet verileri işlenmeye devam eder.

Öğrenci Admin hesabı `b241210106@sakarya.edu.tr` (`SeedAyarlari:OgrenciAdminParolasi`) ile; `nehirkaynamazoglu@gmail.com`, `admin@veterinerklinik.local`, `veteriner@veterinerklinik.local` ve `uye@veterinerklinik.local` hesapları ise `SeedAyarlari:VarsayilanParola` ile hazırlanır. Seed veteriner ve müşteri hesapları da aynı gizli seed parolasını kullanır. Hesap parolası kaynak kodunda veya `appsettings.json` içinde tutulmaz.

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
- `Admin` tüm randevuları yönetir; veteriner yalnızca kendi profiline ve kendisine atanmış hastalara ait randevuları görüp yönetebilir; üye yalnızca kendi hayvanlarına randevu isteği açabilir ve kendi randevusunu iptal edebilir.
- Randevu oluşturma sırasında hayvan sahipliği, hizmet-veteriner eşleşmesi, müsaitlik ve saat çakışmaları servis katmanında doğrulanır.
- Durum geçişleri servis katmanında rol ve mevcut duruma göre denetlenir: `Beklemede` durumundaki randevu onaylanabilir, reddedilebilir veya iptal edilebilir; `Onaylandi` durumundaki randevu iptal edilebilir ya da bitiş zamanı geldikten sonra tamamlanabilir. Erken tamamlama isteği açıklayıcı hata mesajıyla reddedilir. MVC formu doğrulama/çakışma hatalarını belirgin özet kutusunda gösterir ve gönderilen alan değerlerini korur.
- Veterinerler yalnızca kendilerine atanmış randevuları ve bu randevularla ilişkili hastaların kayıtlarını görür; üyeler yalnızca kendi hayvan ve randevu kayıtlarına erişir. Bu kapsam MVC, REST API ve MCP araçlarında ortak erişim servisiyle uygulanır.
- Yeni randevu `Beklemede` durumunda açılır. Çakışma hesabı hizmet süresini kapsar; PostgreSQL transaction advisory lock aynı veteriner/gün için eşzamanlı rezervasyon kontrolünü sıraya alır.
- Liste ekranları veritabanı tarafında `IQueryable` filtreleme, sıralama ve `Skip`/`Take` sayfalaması yapar. Metin aramasında PostgreSQL `ILIKE` kullanılır; Türkçe sıralama davranışı veritabanı/kolasyon ayarına bağlıdır.

## Raporlama, hizmet talepleri ve uyarılar

- `Admin` ve `Veteriner` rolleri Raporlar ekranında hayvan/randevu toplamlarını, randevu durum dağılımını, hizmet ve veteriner özetlerini, yaklaşan ve geciken aşıları görüntüler.
- Veterinerler hizmet taleplerini kendi hesaplarından gönderir; yalnızca Admin onayı sonrasında `VeterinerHizmet` eşleşmesi oluşturulur. Randevu formu, seçilen hizmete göre bu onaylı eşleşmeleri listeler.
- Sonraki dozu geçmiş aşılar `Gecikmiş`, bugünden sonraki 7 gün içinde olanlar `Yaklaşıyor` olarak gösterilir. Onaylı randevular yalnızca bitiş zamanı geçtikten sonra otomatik olarak `Tamamlandi` durumuna alınır.
- `20261210113221_VeterinerHizmetTalepleri`, `20261210120000_RandevuDurumSirasi` ve `20261210132051_RandevuMuayeneNotu` migration'larını uygulamak için proje kökünde `dotnet ef database update --project VeterinerKlinik.Web` komutunu çalıştırın. Durum sırası migration'ı eski enum değerlerini korumalı olarak yeniden eşler.
- Tamamlanmış randevularda muayene notu veteriner/Admin tarafından kaydedilebilir. Rapor ciro hesabı yalnızca `Tamamlandi` durumundaki randevu ücretlerini gerçekleşen ciroya dahil eder.
- Hayvan fotoğrafları `.jpg`, `.jpeg`, `.png` veya `.webp` biçiminde, en fazla 5 MB olacak şekilde `wwwroot/images/` altına kaydedilir. Fotoğraf bulunmaması halinde varsayılan yer tutucu gösterilir.
- Bulunamayan sayfalar Türkçe 404 ekranına yönlendirilir. Ana sayfadaki klinik ve hizmet görselleri `wwwroot/images` altındaki JPG ve WebP dosyalarından sunulur.

## Veri modeli

```mermaid
erDiagram
    ASPNETUSERS ||--o| VETERINER : "Identity hesabı"
    ASPNETUSERS ||--o{ EVCILHAYVAN : "sahip"
    KLINIK ||--o{ VETERINER : "çalıştırır"
    VETERINER ||--o{ VETERINERMUSAITLIK : "takvim"
    VETERINER ||--o{ VETERINERHIZMET : "uzmanlık"
    HIZMET ||--o{ VETERINERHIZMET : "eşleşme"
    VETERINER ||--o{ VETERINERHIZMETTALEBI : "talep"
    HIZMET ||--o{ VETERINERHIZMETTALEBI : "istenen hizmet"
    EVCILHAYVAN ||--o{ ASIKAYDI : "aşı geçmişi"
    VETERINER ||--o{ ASIKAYDI : "uygular"
    EVCILHAYVAN ||--o{ RANDEVU : "randevu"
    VETERINER ||--o{ RANDEVU : "kabul eder"
    HIZMET ||--o{ RANDEVU : "kapsar"
    VETERINERHIZMET {
        int VeterinerId PK, FK
        int HizmetId PK, FK
    }
    RANDEVU {
        int Id PK
        datetime BaslangicZamani
        datetime BitisZamani
        string Durum
        string MuayeneNotu
    }
```

`VeterinerHizmet` bileşik anahtarlı eşleştirme tablosudur. Muayene notu ayrı tablo değil, `Randevu` alanıdır. İlişkilerde kayıt bütünlüğünü korumak için `Restrict` silme davranışı kullanılır. Başlangıç verileri migration `HasData` yerine uygulama başlangıcında idempotent `SeedVerisi.InitializeAsync` ile hazırlanır.

## REST API

API uçları Identity oturumu ve rol gerektirir. Üye yalnızca kendi randevu/aşı verisini, veteriner yalnızca kendisine atanmış randevu ve hastaları, Admin ise tüm kayıtları görür. `ApiIstekleri.http` içindeki `@authCookie` değerini oturum açtıktan sonra tarayıcı geliştirici araçlarından alınan `.AspNetCore.Identity.Application` cookie değeriyle değiştirin.

| Metot ve uç | Erişim / amaç |
|---|---|
| `GET /api/veterinerler?uzmanlik=...&hizmetId=1&aktifMi=true` | Oturum açmış kullanıcı; uzmanlık, hizmet ve aktiflik filtreleri |
| `GET /api/randevular/uygunluk?hizmetId=1&tarih=YYYY-MM-DD` | Oturum açmış kullanıcı; süreyi dikkate alan boş aralıklar |
| `GET /api/randevular` ve `GET /api/randevular/{id}` | Rol ve sahiplik kapsamındaki randevular |
| `POST /api/randevular` | Üye kendi hesabına; Admin/Veteriner `uyeId` belirterek randevu isteği açar |
| `GET /api/evcilhayvanlar/{id}/asilar` | Erişim kapsamındaki hayvanın aşı geçmişi |
| `GET /api/raporlar/hizmet-ciro` | Admin tüm veriyi, Veteriner kendi kapsamını görür |

Örnek `POST /api/randevular` isteği (Admin/Veteriner için `uyeId` eklenir; üye bu alanı göndermemelidir):

```json
{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "baslangicZamani": "2026-12-20T10:00:00+03:00",
  "sikayet": "Kontrol muayenesi",
  "uyeId": "uye-identity-id"
}
```

Başarılı yanıt `201 Created` ve `Location` başlığı döndürür; yeni randevunun durumu `Beklemede` olur. Örnek yanıt:

```json
{
  "id": 12,
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "sahipId": "uye-identity-id",
  "veterinerId": 1,
  "veterinerAdi": "Ayşe Demir",
  "hizmetId": 1,
  "hizmetAdi": "Muayene",
  "baslangicZamani": "2026-12-20T07:00:00+00:00",
  "bitisZamani": "2026-12-20T07:30:00+00:00",
  "ucret": 500.00,
  "durum": "Beklemede",
  "sikayet": "Kontrol muayenesi"
}
```

Uygulama geliştirme ortamında `/openapi/v1.json` adresinde OpenAPI belgesi sunar. API istek/yanıt örneklerini çalıştırmak için VS Code REST Client ile `VeterinerKlinik.Web/ApiIstekleri.http` dosyasını kullanın. Kimlik doğrulaması yoksa `401`, rol yetkisi yoksa `403`, erişim kapsamı dışında kalan kayıtlar bulunamadı gibi `404` döner.

## MCP araçları

Uygulama `POST /mcp` üzerinde kimlik doğrulamalı, rol kontrollü ve stateless Streamable HTTP MCP sunucusu sunar. Sunucuya `.AspNetCore.Identity.Application` oturum cookie'siyle bağlanın; yalnızca `Admin`, `Veteriner` ve `Uye` rolleri kabul edilir.

`MCP Inspector` ile yerel test:

1. User Secrets ve PostgreSQL hazırken uygulamayı `dotnet run --project VeterinerKlinik.Web` ile çalıştırın (`http://localhost:5084`).
2. Ayrı terminalde `npx -y @modelcontextprotocol/inspector` çalıştırın.
3. Inspector'da Streamable HTTP transport ve `http://localhost:5084/mcp` adresini seçin. Uygulamada oturum açtıktan sonra Inspector bağlantısına `.AspNetCore.Identity.Application` cookie'sini ekleyin.
4. Araçları listeleyip test edin:
   - `uygun_saatler(hizmetId, tarih)`: aktif hizmet için uygun veteriner ve boş aralıkları verir.
   - `asi_takvimi(evcilHayvanId)`: yalnızca rolün erişebildiği hayvanın aşı geçmişini verir.
   - `randevu_olustur(evcilHayvanId, veterinerId, hizmetId, baslangicZamani, uyeId, sikayet)`: veri yazar; ortak randevu servisi sahiplik, hizmet süresi, uygunluk ve çakışma kurallarını uygular. Üye yalnızca kendi hayvanı için işlem yapabilir.

## Migration'lar

Mevcut migration zinciri: `InitialCreate`, `NobetciMusaitlik`, `VeterinerHizmetTalepleri`, `RandevuDurumSirasi`, `RandevuMuayeneNotu`. Model şeması değişirse önce `dotnet ef migrations add <MigrationAdi> --project VeterinerKlinik.Web`, ardından `dotnet ef database update --project VeterinerKlinik.Web` çalıştırın. Migration `Up()` içinde veri kaybı uyarısı varsa uygulamadan önce mevcut veritabanının yedeğini alın. Bu değişiklik seti veritabanı şemasını değiştirmez ve yeni migration gerektirmez.
