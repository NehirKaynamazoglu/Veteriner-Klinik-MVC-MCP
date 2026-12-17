using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner + "," + KullaniciRolleri.Uye)]
public class EvcilHayvanController(IEvcilHayvanServisi evcilHayvanServisi) : Controller
{
    // Arama ve sayfa numarası adresteki parametrelerden gelir; erişebildiğimiz hayvan listesini gösterir.
    // ViewData arama değerini yalnızca bu istekte sayfaya taşır.
    public async Task<IActionResult> Index(
        string? arama, int page = 1, CancellationToken cancellationToken = default)
    {
        var hayvanlar = await evcilHayvanServisi.HayvanlariSayfalaAsync(
            KullaniciId, AktifRol, arama, page, cancellationToken);
        ViewData["Arama"] = arama;
        return View(hayvanlar);
    }

    // Adresteki id ile hayvanı bulur; bulunamazsa 404, bulunursa detay sayfasını döndürür.
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await evcilHayvanServisi.HayvanGetirAsync(id, KullaniciId, AktifRol);
        return hayvan is null
            ? NotFound()
            : View(new EvcilHayvanDetayViewModel
            {
                Hayvan = hayvan,
                YoneticiMi = User.IsInRole(KullaniciRolleri.Admin)
            });
    }

    // Yeni kayıt formunu açar; veterinerlerin yeni hayvan kaydı açmasına izin verilmez.
    public async Task<IActionResult> Olustur()
    {
        if (User.IsInRole(KullaniciRolleri.Veteriner))
        {
            return Forbid();
        }

        var model = new EvcilHayvanFormViewModel
        {
            SahipId = User.IsInRole(KullaniciRolleri.Admin) ? string.Empty : KullaniciId ?? string.Empty
        };
        await SahipSecenekleriniDoldurAsync(model);
        return View("Form", model);
    }

    [HttpGet]
    // GET isteği adresteki id'ye göre kaydı bulup düzenleme formunu hazırlar.
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await evcilHayvanServisi.HayvanGetirAsync(id, KullaniciId, AktifRol);
        if (hayvan is null)
        {
            return NotFound();
        }

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            SahipId = hayvan.SahipId,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            Cinsiyet = hayvan.Cinsiyet,
            Notlar = hayvan.Notlar,
            MevcutFotoYolu = hayvan.FotoYolu
        };
        await SahipSecenekleriniDoldurAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // POST ile form alanları model nesnesine bağlanır; doğrulama geçerse kaydedip listeye yönlendirir.
    // Form modeli entity'den ayrı olduğu için kullanıcı yalnızca izin verilen alanları gönderebilir.
    public async Task<IActionResult> Kaydet(EvcilHayvanFormViewModel model)
    {
        if (User.IsInRole(KullaniciRolleri.Veteriner) && model.Id == 0)
        {
            return Forbid();
        }

        // Veteriner düzenlerken kayıt sahibini değiştiremesin diye mevcut kaydın sahibini koruyoruz.
        var ownerId = User.IsInRole(KullaniciRolleri.Admin) ? model.SahipId : KullaniciId;
        if (User.IsInRole(KullaniciRolleri.Veteriner))
        {
            var existing = await evcilHayvanServisi.HayvanGetirAsync(
                model.Id, KullaniciId, AktifRol);
            if (existing is null)
            {
                return NotFound();
            }

            model.SahipId = existing.SahipId;
        }
        else
        {
            model.SahipId = ownerId ?? string.Empty;
        }

        if (!ModelState.IsValid)
        {
            await FormSecenekleriniDoldurAsync(model);
            return View("Form", model);
        }

        try
        {
            var saved = await evcilHayvanServisi.HayvanKaydetAsync(new EvcilHayvan
            {
                Id = model.Id,
                SahipId = model.SahipId,
                Ad = model.Ad,
                Tur = model.Tur,
                Irk = model.Irk,
                DogumTarihi = model.DogumTarihi,
                Kilo = model.Kilo,
                Cinsiyet = model.Cinsiyet,
                Notlar = model.Notlar
            }, model.Foto, KullaniciId, AktifRol);
            if (!saved)
            {
                ModelState.AddModelError(string.Empty,
                    "Hayvan kaydı kaydedilemedi. Sahip seçimini ve kayıt yetkinizi kontrol edin.");
                await FormSecenekleriniDoldurAsync(model);
                return View("Form", model);
            }

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidDataException exception)
        {
            ModelState.AddModelError(nameof(model.Foto), exception.Message);
            await FormSecenekleriniDoldurAsync(model);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // POST ile id üzerinden silme işlemi yapılır; sonuç mesajı TempData ile yönlendirme sonrasına taşınır.
    public async Task<IActionResult> Sil(int id)
    {
        try
        {
            await evcilHayvanServisi.SilAsync(id, KullaniciId, AktifRol);
            TempData["Bilgi"] = "Evcil hayvan kaydı silindi.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Hata"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    // Hayvan id'si, arama ve sayfa numarası adres/form parametrelerinden gelir; eşleşen aşıları listeler.
    // ViewData bu istekteki filtreleri görünümde tutar, iptal işareti uzun sorgunun durdurulmasına yardım eder.
    public async Task<IActionResult> Asilar(
        int? evcilHayvanId,
        string? arama,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (evcilHayvanId.HasValue
            && await evcilHayvanServisi.HayvanGetirAsync(
                evcilHayvanId.Value, KullaniciId, AktifRol) is null)
        {
            return NotFound();
        }

        ViewData["EvcilHayvanId"] = evcilHayvanId;
        ViewData["Arama"] = arama;
        return View(await evcilHayvanServisi.AsilariSayfalaAsync(
            KullaniciId, AktifRol, evcilHayvanId, arama, page, cancellationToken));
    }

    // İsteğe bağlı hayvan id'sini kontrol edip yeni aşı formunu ve seçim listelerini hazırlar.
    public async Task<IActionResult> AsiOlustur(int? evcilHayvanId)
    {
        if (evcilHayvanId.HasValue
            && await evcilHayvanServisi.HayvanGetirAsync(
                evcilHayvanId.Value, KullaniciId, AktifRol) is null)
        {
            return NotFound();
        }

        var model = new AsiKaydiFormViewModel
        {
            EvcilHayvanId = evcilHayvanId
        };
        await AsiSecenekleriniDoldurAsync(model);
        return View("AsiForm", model);
    }

    // Adresteki aşı id'siyle kaydı bulur ve var olan değerleri forma taşır.
    public async Task<IActionResult> AsiDuzenle(int id)
    {
        var asi = await evcilHayvanServisi.AsiGetirAsync(id, KullaniciId, AktifRol);
        if (asi is null)
        {
            return NotFound();
        }

        var model = new AsiKaydiFormViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            AsiAdi = asi.AsiAdi,
            UygulamaTarihi = asi.UygulamaTarihi,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            VeterinerId = asi.VeterinerId,
            Not = asi.Not
        };
        await AsiSecenekleriniDoldurAsync(model);
        return View("AsiForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // POST formundaki değerleri aşı kaydına dönüştürür; geçersiz veri varsa seçimleri yeniden yükleyip formu gösterir.
    public async Task<IActionResult> AsiKaydet(AsiKaydiFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var saved = await evcilHayvanServisi.AsiKaydetAsync(new AsiKaydi
            {
                Id = model.Id,
                EvcilHayvanId = model.EvcilHayvanId!.Value,
                AsiAdi = model.AsiAdi,
                UygulamaTarihi = model.UygulamaTarihi,
                SonrakiDozTarihi = model.SonrakiDozTarihi,
                VeterinerId = model.VeterinerId!.Value,
                Not = model.Not
            }, KullaniciId, AktifRol);
            if (saved)
            {
                return RedirectToAction(nameof(Asilar), new { evcilHayvanId = model.EvcilHayvanId });
            }

            ModelState.AddModelError(string.Empty,
                "Aşı kaydı kaydedilemedi. Hayvan sahipliğini, veterineri ve doz tarihlerini kontrol edin.");
        }

        await AsiSecenekleriniDoldurAsync(model);
        return View("AsiForm", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // Aşı id'si ile silmeyi dener; sonuç mesajını yönlendirme sonrasında göstermek için TempData'ya yazar.
    public async Task<IActionResult> AsiSil(int id, int? evcilHayvanId)
    {
        var deleted = await evcilHayvanServisi.AsiSilAsync(id, KullaniciId, AktifRol);
        TempData[deleted ? "Bilgi" : "Hata"] = deleted
            ? "Aşı kaydı silindi."
            : "Aşı kaydı bulunamadı veya bu kaydı silme yetkiniz yok.";
        return RedirectToAction(nameof(Asilar), new { evcilHayvanId });
    }

    // Oturumdaki kişinin kimliği ve rolü, servislerin hangi kayıtları göstermesi gerektiğini belirler.
    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string AktifRol =>
        User.IsInRole(KullaniciRolleri.Admin) ? KullaniciRolleri.Admin
        : User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciRolleri.Veteriner
        : KullaniciRolleri.Uye;

    // Yalnızca yöneticiler sahip listesini görebildiği için seçimleri gerektiğinde doldurur.
    private async Task SahipSecenekleriniDoldurAsync(EvcilHayvanFormViewModel model)
    {
        if (!User.IsInRole(KullaniciRolleri.Admin))
        {
            return;
        }

        var members = await evcilHayvanServisi.UyeHesaplariniListeleAsync();
        model.Sahipler = members.Select(item =>
            new SelectListItem($"{item.Ad} {item.Soyad} ({item.Email})", item.Id)).ToList();
    }

    // Form tekrar gösterilecekse sahip listesini ve varsa mevcut fotoğraf yolunu yeniden yükler.
    private async Task FormSecenekleriniDoldurAsync(EvcilHayvanFormViewModel model)
    {
        await SahipSecenekleriniDoldurAsync(model);
        if (model.Id > 0)
        {
            var existingPet = await evcilHayvanServisi.HayvanGetirAsync(
                model.Id, KullaniciId, AktifRol);
            model.MevcutFotoYolu = existingPet?.FotoYolu;
        }
    }

    // Aşı formundaki hayvan ve veteriner açılır listelerini servislerden getirir.
    private async Task AsiSecenekleriniDoldurAsync(AsiKaydiFormViewModel model)
    {
        var pets = await evcilHayvanServisi.HayvanlariListeleAsync(KullaniciId, AktifRol);
        var veterinarians = await evcilHayvanServisi.AsiVeterinerleriniListeleAsync(KullaniciId, AktifRol);
        model.EvcilHayvanlar = pets.Select(item =>
            new SelectListItem($"{item.Ad} ({item.Sahip.Ad} {item.Sahip.Soyad})", item.Id.ToString())).ToList();
        model.Veterinerler = veterinarians.Select(item =>
            new SelectListItem(item.AdSoyad, item.Id.ToString())).ToList();
    }
}
