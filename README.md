# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (VeterinerKlinik.Web)

## Proje kimlik bilgileri

- **Proje Başlığı:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi (VeterinerKlinik.Web)
- **Öğrenci Numarası:** B241210106
- **Adı Soyadı:** Nehir Kaynamazoğlu
- **Ders Grubu:** 1-A
- **GitHub Bağlantısı:** [NehirKaynamazoglu/Veteriner-Klinik-MVC-MCP](https://github.com/NehirKaynamazoglu/Veteriner-Klinik-MVC-MCP)

## Proje Tanıtımı ve Amacı

Veteriner kliniklerinde hayvan sahibi, evcil hayvan, veteriner, hizmet ve randevu bilgilerinin farklı yerlerde takip edilmesi karışıklığa ve randevu çakışmalarına yol açabilir. Bu proje, bu bilgileri tek bir web uygulamasında toplar. Klinik çalışanları hasta ve randevu kayıtlarını yönetebilir; hayvan sahipleri kendi hayvanlarının sağlık bilgilerini ve randevularını takip edebilir. Aşı geçmişi, yaklaşan dozlar ve tamamlanmış randevular da raporlarda görüntülenir.

Uygulama ASP.NET Core MVC yapısını kullanır. Controller'lar istekleri karşılar, servisler iş kurallarını yürütür, modeller veriyi taşır ve Razor görünümleri web sayfalarını üretir. Entity Framework Core, LINQ sorgularını PostgreSQL sorgularına çevirerek kayıtları okumayı ve güncellemeyi sağlar. ASP.NET Core Identity kullanıcı girişi ile Admin, Veteriner ve Üye rollerini yönetir. REST API, aynı işlevlerin JSON üzerinden kullanılmasını; MCP (Model Context Protocol) araçları ise uygun saat sorgulama, aşı takvimi görüntüleme ve randevu oluşturma işlemlerinin MCP istemcilerinden çağrılmasını sağlar.

## Kullanılan Teknolojiler

Sürüm bilgileri proje hedefi, [VeterinerKlinik.Web.csproj](VeterinerKlinik.Web/VeterinerKlinik.Web.csproj) ve projede bulunan statik dosyalardan alınmıştır.

| Teknoloji | Projedeki sürüm / durum | Kullanım amacı |
|---|---|---|
| .NET / ASP.NET Core | `net10.0` hedef çatısı | MVC web uygulaması, REST API ve middleware |
| Entity Framework Core | `10.0.16` (Design paketi) | Veritabanı eşleme, sorgular ve migration'lar |
| ASP.NET Core Identity EF | `10.0.16` | Kullanıcı hesabı, parola ve rol yönetimi |
| Npgsql.EntityFrameworkCore.PostgreSQL | `10.0.0` | EF Core ile PostgreSQL bağlantısı |
| PostgreSQL | Kullanılan veritabanı; sunucu sürümü projede sabitlenmemiş | Kalıcı uygulama verileri |
| Microsoft.AspNetCore.OpenApi | `10.0.16` | Geliştirme ortamında OpenAPI belgesi |
| ModelContextProtocol.AspNetCore | `2.4.1` | MCP Streamable HTTP sunucusu ve araçları |
| Bootstrap | `5.3.3` (projedeki `wwwroot/lib/bootstrap` dosyaları) | Duyarlı sayfa düzeni ve arayüz bileşenleri |
| LINQ / System.Text.Json | .NET ile gelen bileşenler | Sorgu yazımı ve API JSON dönüşümü |

Proje `UseNpgsql` ile PostgreSQL kullanır; `.csproj` içinde SQLite sağlayıcısı veya SQLite paketi yoktur. Bootstrap statik dosyaları projede yer alır ve NuGet paket referansı olarak değil, `wwwroot/lib` altında kullanılır.

## Proje Özellikleri ve Ödev Gereksinimlerinin Karşılanması

- **Klinik yönetimi:** Klinik adı, adresi, telefonu, açılış/kapanış saatleri ve aktiflik bilgisi listelenir, görüntülenir ve yönetici tarafından düzenlenir.
- **Veteriner yönetimi:** Veteriner profilleri uzmanlık, biyografi, klinik ve Identity hesabıyla ilişkilendirilir. Veterinerler müsaitlik saatleri tanımlayabilir. Hizmet talepleri yönetici tarafından onaylanınca veteriner-hizmet eşleşmesi eklenir.
- **Hayvan sahibi ve evcil hayvan kayıtları:** Yönetici kullanıcı/rol yönetimi yapar. Hayvan kayıtları eklenebilir, görüntülenebilir, düzenlenebilir ve ilişkili kayıt yoksa silinebilir. Fotoğraflar dosya türü ve boyut kontrolünden geçirilir.
- **Aşı ve muayene bilgileri:** Aşı adı, uygulama ve sonraki doz tarihi, veteriner ve not bilgileri saklanır. Muayene notu randevu üzerinde tutulur ve tamamlanmış randevuda yetkili Admin veya Veteriner tarafından güncellenebilir.
- **Randevu yönetimi:** Randevular başlangıç saati, hizmet süresi, veteriner müsaitliği, klinik çalışma saatleri ve mevcut randevulara göre kontrol edilir. Yeni istek `Beklemede` durumunda açılır. Durum geçişleri servis katmanında kurallara göre doğrulanır. Aynı veteriner ve gün için eşzamanlı rezervasyonların çakışmaması amacıyla PostgreSQL transaction advisory lock kullanılır.
- **Raporlama:** Rolün erişebildiği hayvan ve randevulara göre toplamlar, randevu durumları, hizmet/veteriner özetleri ve yaklaşan/geciken aşılar gösterilir. Ciro toplamına yalnızca tamamlanmış randevular dahil edilir.

### Roller, yetkilendirme ve kayıt erişimi

`Program.cs` içinde ASP.NET Core Identity ve rol tabanlı yetkilendirme kurulur. Yönetim ekranları `[Authorize(Roles = ...)]` ile sınırlandırılır. Uygulamadaki roller:

| Rol | Erişim özeti |
|---|---|
| **Admin** | Kullanıcı, klinik ve hizmet yönetimi; tüm veteriner, evcil hayvan, aşı ve randevu kayıtlarına erişim; hizmet talebi kararı ve raporlar |
| **Veteriner** | Kendi veteriner profiliyle ilişkili hastalar ve randevular; kendi müsaitlik ve hizmet talepleri; yetkili olduğu muayene notları ve raporlar |
| **Üye** | Kendi evcil hayvanları ve bu hayvanlara ait aşı/randevular; randevu isteği oluşturma ve kendi randevusunu iptal etme |

Kayıt erişimi yalnızca URL'den gelen `id` değerine bırakılmaz. `KullaniciVeriErisimiServisi`, oturumdaki Identity kullanıcı kimliği ve rolüyle hayvan/randevu sorgularını sınırlar. Veteriner yalnızca kendi hesabına bağlı veteriner profili üzerinden ilişkilendirilen hastaları görür; üye yalnızca sahibi olduğu hayvanları görür. Düzenleme ve silme işlemleri de erişim kapsamındaki sorgularla kaydı yeniden bulur. Randevu oluştururken gönderilen hayvanın gerçekten seçilen üyeye ait olması denetlenir; üye başka bir `UyeId` kullanarak farklı hesap adına işlem yapamaz. Böylece adres veya gövde içindeki ID değerlerini değiştirerek başka kullanıcının verisine erişme (IDOR) engellenmeye çalışılır.

### Doğrulama

Form ViewModel'lerinde `[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[Compare]` gibi Data Annotations kuralları kullanılır. Özel `FotoDosyasiAttribute`, fotoğrafın dosya boyutu/türü kontrolüne katılır. MVC POST action'ları `ModelState.IsValid` ile form verisini sunucuda doğrular; uygun formlarda jQuery Validation ve unobtrusive doğrulama betikleri de tarayıcı tarafında hata gösterir. API controller'larındaki `[ApiController]` ve istek DTO'larındaki doğrulamalar hatalı model için `400 Bad Request` yanıtı üretir. Müsaitlik, sahiplik ve randevu çakışması gibi iş kuralları ayrıca servis katmanında kontrol edilir.

## Veritabanı Modeli ve ER Diyagramı

`AppDbContext`, Identity tablolarına ek olarak dokuz `DbSet` tanımlar. `UygulamaKullanicisi`, `IdentityDbContext<UygulamaKullanicisi>` üzerinden gelir; bu nedenle aşağıdaki uygulama modeli toplam on varlıktan oluşur. `Id` alanları birincil anahtar (PK), `FK` sütunları ise başka tablodaki kayda bağlı yabancı anahtardır.

| Varlık / tablo | Birincil anahtar (PK) | Yabancı anahtarlar (FK) | Not |
|---|---|---|---|
| `UygulamaKullanicisi` (`AspNetUsers`) | `Id` (`string`, Identity'den) | — | Ad, soyad ve kayıt tarihi uygulama alanlarıdır; Identity ayrıca kendi rol/oturum tablolarını yönetir. |
| `Klinik` | `Id` (`int`) | — | Veteriner profillerinin bağlı olduğu klinik. |
| `Hizmet` | `Id` (`int`) | — | `Ucret`: `decimal(10,2)`. |
| `Veteriner` | `Id` (`int`) | `KlinikId` → `Klinik.Id`; `UygulamaKullanicisiId` → `AspNetUsers.Id` | Identity hesabı ile bire bir ilişkilidir. |
| `VeterinerMusaitlik` | `Id` (`int`) | `VeterinerId` → `Veteriner.Id` | Gün, başlangıç/bitiş saati, nöbet ve aktiflik bilgisi. |
| `VeterinerHizmet` | `(VeterinerId, HizmetId)` bileşik PK | `VeterinerId` → `Veteriner.Id`; `HizmetId` → `Hizmet.Id` | Veteriner ve hizmet arasındaki çoktan çoğa eşleştirme. |
| `VeterinerHizmetTalebi` | `Id` (`int`) | `VeterinerId` → `Veteriner.Id`; `HizmetId` → `Hizmet.Id` | Talep durumu ve oluşturulma zamanı. |
| `EvcilHayvan` | `Id` (`int`) | `SahipId` → `AspNetUsers.Id` | `Kilo`: `decimal(5,2)`. |
| `AsiKaydi` | `Id` (`int`) | `EvcilHayvanId` → `EvcilHayvan.Id`; `VeterinerId` → `Veteriner.Id` | Hayvanın aşı geçmişi. |
| `Randevu` | `Id` (`int`) | `EvcilHayvanId` → `EvcilHayvan.Id`; `VeterinerId` → `Veteriner.Id`; `HizmetId` → `Hizmet.Id` | `Ucret`: `decimal(10,2)`; muayene notu bu tabloda tutulur. |

`AppDbContext.OnModelCreating` içinde `Hizmet.Ucret` ve `Randevu.Ucret` hassasiyeti `decimal(10,2)`, `EvcilHayvan.Kilo` hassasiyeti `decimal(5,2)` olarak tanımlanır. Uygulama varlıkları arasındaki ilişkilerde `DeleteBehavior.Restrict` kullanılır; bağlı kayıt varken ana kaydın zincirleme silinmesi engellenir. `VeterinerHizmet` tablosunun iki FK alanı birlikte bileşik PK'dir.

![ER Diyagramı](docs/er-diyagrami.png)

Şema migration'ları `VeterinerKlinik.Web/Migrations` altında bulunur. Başlangıç ve örnek veriler migration `HasData` ile değil, uygulama açılışında `SeedVerisi.InitializeAsync` ile hazırlanır. Seed işlemi var olan kayıtları güncelleyebildiği için örnek kayıtlar başlatma sırasında yinelenmeden işlenir.

## REST API Uç Noktaları ve Örnek İstek/Cevap

API controller'larının temel adresi `api/[controller]` biçimindedir. Aşağıdaki yollar küçük harfle gösterilmiştir; HTTP adresleri harf büyüklüğüne duyarsızdır. İsteklerde ASP.NET Core Identity oturum çerezi gerekir. `Program.cs`, API ve MCP yollarında giriş/yetki hatalarını sayfaya yönlendirmek yerine doğrudan `401` veya `403` durum kodu olarak döndürür.

| Metot ve yol | Amaç / parametre | Başarılı yanıt | Önemli hata kodları |
|---|---|---|---|
| `GET /api/veterinerler` | İsteğe bağlı `uzmanlik`, `hizmetId`, `aktifMi` sorgu filtreleriyle veteriner arar. | `200` — `VeterinerApiDto[]` | `400` — geçersiz `hizmetId`; `401` — oturum yok; `403` — rol uygun değil |
| `GET /api/randevular` | Oturum sahibinin rolü ve kayıt erişimi kapsamındaki randevuları listeler. | `200` — `RandevuApiDto[]` | `401`, `403` |
| `GET /api/randevular/{id}` | URL'deki `id` ile erişilebilir tek randevuyu getirir. | `200` — `RandevuApiDto` | `404` — kayıt bulunamadı veya erişim kapsamında değil; `401`, `403` |
| `GET /api/randevular/uygunluk?hizmetId=1&tarih=YYYY-MM-DD` | Sorgu parametrelerinden hizmet ve tarihi alıp uygun veteriner/saatleri hesaplar. | `200` — `VeterinerUygunlukApiDto[]` | `400` — tarih/hizmet geçersiz veya hizmet aktif değil; `401`, `403` |
| `POST /api/randevular` | JSON gövdesinden randevu ister. Admin/Veteriner için hayvan sahibinin `uyeId` alanı gerekir; Üye kendi hesabını kullanır. | `201 Created` — `RandevuApiDto` ve `Location` başlığı | `400` — istek, sahiplik veya randevu kuralı geçersiz; `401`, `403`; `500` — kayıt sonrası yanıt yüklenemezse |
| `GET /api/evcilhayvanlar/{id}/asilar` | URL'deki hayvan `id` değeri için aşı geçmişi, yaklaşan ve geciken dozları getirir. | `200` — `EvcilHayvanAsiApiDto` | `404` — hayvan bulunamadı/erişim kapsamı dışında; `401`, `403` |
| `GET /api/raporlar/hizmet-ciro` | Admin'in tüm, Veteriner'in kendi erişim kapsamındaki hizmet gelir özetini getirir. | `200` — `HizmetCiroApiDto[]` | `401`, `403` |

`[ApiController]` istek DTO'sundaki `[Required]`/`[Range]` gibi kurallar başarısız olduğunda `400` döndürür. JSON yanıtlarında enum değerleri `Program.cs` içindeki `JsonStringEnumConverter` nedeniyle metin olarak yazılır.

API istekleri için [ApiIstekleri.http](VeterinerKlinik.Web/ApiIstekleri.http) dosyası kullanılabilir. Dosyada gerçek bir veteriner listeleme isteği ve kimlik doğrulama çerezi için yalnızca yer tutucu bulunur:

```http
@baseUrl = http://localhost:5084
@authCookie = paste-auth-cookie-here

GET {{baseUrl}}/api/veterinerler
Cookie: .AspNetCore.Identity.Application={{authCookie}}
```

Yeni bir veritabanında başlangıç verileri ve parola ayarları oluşturulduğunda bu istek `VeterinerApiDto` listesini döndürür. Aşağıda seed verisindeki demo veterinerin DTO biçimi gösterilmiştir. Sayısal kimlikler ve liste içeriği mevcut veritabanına göre farklı olabilir:

```json
[
  {
    "id": 1,
    "adSoyad": "Ayşe Demir",
    "uzmanlikAlani": "Küçük Hayvan Sağlığı",
    "klinikId": 1,
    "klinikAdi": "Veteriner Klinik Merkezi",
    "aktifMi": true,
    "hizmetler": [
      "Genel Muayene"
    ]
  }
]
```

## Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol)

`KlinikMcpAraclari` sınıfı `ModelContextProtocol.AspNetCore` ile sunucu araçlarını tanımlar. `Program.cs`, MCP Streamable HTTP taşımasını stateless olarak ayarlar ve araçları `/mcp` adresine bağlar. MCP uç noktası `McpAuthenticatedRoles` politikasını kullanır; yalnızca kimliği doğrulanmış **Admin**, **Veteriner** veya **Üye** rollerine izin verilir. Araçlar girdileri doğrudan veritabanına yazmak yerine ortak `IApiSorguServisi` ve `IRandevuServisi` servislerini çağırır.

| MCP aracı | Parametreler | İşleyiş |
|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` (`YYYY-MM-DD`) | `IApiSorguServisi.UygunluguGetirAsync` ile aktif hizmeti, çalışma saatlerini, randevuları ve boş aralıkları kontrol eder. |
| `asi_takvimi` | `evcilHayvanId` | MCP isteğindeki kullanıcı kimliği/rolünü çözer ve `IApiSorguServisi.AsiGecmisiniGetirAsync` ile yalnızca erişilebilen hayvanın aşı geçmişini getirir. |
| `randevu_olustur` | `evcilHayvanId`, `veterinerId`, `hizmetId`, `baslangicZamani` (ISO 8601 ve saat dilimi ofseti), `uyeId`, `sikayet` | Oturum rolünü ve sahipliği kontrol eder; ortak `IRandevuServisi.OlusturApiAsync` üzerinden müsaitlik/süre/çakışma kurallarını uygulayarak randevu oluşturur. Üye yalnızca kendi hesabı adına işlem yapabilir; Admin/Veteriner `uyeId` belirtir. |

MCP erişimi ve araç sonuçları, projedeki rol ve veri erişim kurallarına bağlıdır; bu araçlar yetki kapsamını atlamaz. Yerel deneme için uygulamayı çalıştırıp MCP Inspector'ı `/mcp` adresine bağlayın ve kimlik doğrulamasını uygulama oturumuyla yapın. Depodaki Inspector görselleri aşağıdaki bölümde yer alır.

## Ekran Görüntüleri

Bu görseller depoda bulunan `docs` dizininden eklenmiştir.

### Web arayüzü

| Sayfa | Görüntü |
|---|---|
| Ana sayfa | ![Ana sayfa](docs/screenshots/ana-sayfa.png) |
| Klinikler | ![Klinikler](docs/screenshots/klinikler.png) |
| Hizmetler | ![Hizmetler](docs/screenshots/hizmetler.png) |
| Veterinerler | ![Veterinerler](docs/screenshots/veterinerler.png) |
| Kullanıcı yönetimi | ![Kullanıcı yönetimi](docs/screenshots/kullanici-yonetimi.png) |
| Evcil hayvanlar | ![Evcil hayvanlar](docs/screenshots/evcil-hayvanlar.png) |
| Randevular | ![Randevular](docs/screenshots/randevular.png) |
| Raporlar — 1 | ![Raporlar ekranı 1](docs/screenshots/raporlar-1.png) |
| Raporlar — 2 | ![Raporlar ekranı 2](docs/screenshots/raporlar-2.png) |
| Veteriner hizmet taleplerim | ![Veteriner hizmet taleplerim](docs/screenshots/veteriner-hizmet-taleplerim.png) |

### REST API testleri

| Test | Görüntü |
|---|---|
| Veterinerleri GET ile listeleme | ![API GET veterinerler](docs/screenshots/api-get-veterinerler.png) |
| Randevu POST testi | ![API POST randevu](docs/screenshots/api-post-randevu.png) |

### MCP Inspector testleri

| Test | Görüntü |
|---|---|
| Uygun saatler aracı | ![MCP uygun saatler](docs/screenshots/mcp-uygun-saatler.png) |
| Uygun saatler sonucu | ![MCP uygun saatler sonucu](docs/screenshots/mcp-uygun-saatler-sonuc.png) |
| Aşı takvimi aracı | ![MCP aşı takvimi](docs/screenshots/mcp-asi-takvimi.png) |
| Randevu oluşturma aracı | ![MCP randevu oluşturma](docs/screenshots/mcp-rendevu-olustur.png) |

> Depodaki son MCP ekran görüntüsünün gerçek dosya adı `mcp-rendevu-olustur.png` şeklindedir; README bu nedenle mevcut dosya yolunu kullanır.

## Kurulum ve Çalıştırma

### Gereksinimler

- .NET 10 SDK
- PostgreSQL sunucusu
- EF Core CLI (`dotnet ef`) — migration komutları için

### Adımlar

1. Depoyu klonlayıp proje dizinine geçin:

   ```powershell
   git clone https://github.com/NehirKaynamazoglu/Veteriner-Klinik-MVC-MCP.git
   cd Veteriner-Klinik-MVC-MCP
   ```

2. PostgreSQL bağlantı bilgisini kullanıcı sırlarında saklayın. Aşağıdaki parola yer tutucusunu kendi yerel PostgreSQL parolanızla değiştirin; gerçek parola depoya eklenmemelidir:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VeterinerKlinikDb;Username=postgres;Password=<yerel-parolaniz>" --project VeterinerKlinik.Web
   ```

3. Migration ve demo hesapları için parolaları User Secrets'a kaydedin. Güvenlik gereği normal demo hesaplarının parolaları bu README'de paylaşılmaz. Identity parola kuralı normal hesaplar için en az 8 karakter, en az bir büyük harf, küçük harf ve rakam ister:

   ```powershell
   dotnet user-secrets set "SeedAyarlari:VarsayilanParola" "<yerel-demo-parolasi>" --project VeterinerKlinik.Web
   ```

4. Bağımlılıkları geri yükleyin ve migration'ları veritabanına uygulayın:

   ```powershell
   dotnet restore VeterinerKlinik.Web/VeterinerKlinik.Web.csproj
   dotnet ef database update --project VeterinerKlinik.Web
   ```

   `dotnet ef` komutu sisteminizde kurulu değilse, .NET 10 ile uyumlu EF CLI aracını yükleyin:

   ```powershell
   dotnet tool install --global dotnet-ef --version 10.0.16
   ```

5. Uygulamayı başlatın:

   ```powershell
   dotnet run --project VeterinerKlinik.Web
   ```

   `Properties/launchSettings.json` profillerinde HTTP adresi `http://localhost:5084`, HTTPS adresi `https://localhost:7130` olarak ayarlanmıştır. OpenAPI belgesi yalnızca Development ortamında `/openapi/v1.json` adresinde sunulur.

### Demo hesapları

Seed verisi aşağıdaki hesapları hazırlar. Normal demo hesaplarının parolaları kaynak kodda değildir; ilgili User Secrets anahtarında yerel olarak belirlenir. İlgili anahtar boşsa eksik normal hesap oluşturulmaz. Öğrenci Admin hesabı projedeki zorunlu teslim bilgilerine göre `b241210106@sakarya.edu.tr / sau` olarak hazırlanır ve seed sırasında bu parolaya eşitlenir.

| E-posta | Rol | Yerel parola ayarı |
|---|---|---|
| `b241210106@sakarya.edu.tr` | Admin (öğrenci hesabı) | `sau` |
| `admin@veterinerklinik.local` | Admin | `SeedAyarlari:VarsayilanParola` |
| `veteriner@veterinerklinik.local` | Veteriner | `SeedAyarlari:VarsayilanParola` |
| `uye@veterinerklinik.local` | Üye | `SeedAyarlari:VarsayilanParola` |

### Güvenlik ve yapılandırma notu

Bağlantı dizesinin kullanıcı adı/parola bilgileri User Secrets veya uygun bir ortam değişkeninde tutulmalıdır. Depodaki `appsettings.json` içinde bağlantı ayarı bulunmasına rağmen parola içeren bir bağlantı dizesi yoktur. `ApiIstekleri.http` içindeki oturum çerezi de yalnızca yer tutucudur. Projede API anahtarı gerektiren bir dış servis yapılandırması bulunmamaktadır; API ve MCP erişimi ASP.NET Core Identity oturum/rol yetkisiyle sağlanır. Gerçek parolaları, oturum çerezlerini veya gizli anahtarları kaynak dosyalara ya da ekran görüntülerine eklemeyin.

## Migration'lar

Projede bulunan migration zinciri:

1. `20261205191349_InitialCreate`
2. `20261207120113_NobetciMusaitlik`
3. `20261210113221_VeterinerHizmetTalepleri`
4. `20261210120000_RandevuDurumSirasi`
5. `20261210132051_RandevuMuayeneNotu`

Model şeması değiştiğinde yeni migration oluşturup ardından veritabanına uygulayın:

```powershell
dotnet ef migrations add <MigrationAdi> --project VeterinerKlinik.Web
dotnet ef database update --project VeterinerKlinik.Web
```
