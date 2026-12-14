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
    public async Task<IActionResult> Index(
        string? arama, int page = 1, CancellationToken cancellationToken = default)
    {
        var hayvanlar = await evcilHayvanServisi.HayvanlariSayfalaAsync(
            KullaniciId, AktifRol, arama, page, cancellationToken);
        ViewData["Arama"] = arama;
        return View(hayvanlar);
    }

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
    public async Task<IActionResult> Kaydet(EvcilHayvanFormViewModel model)
    {
        if (User.IsInRole(KullaniciRolleri.Veteriner) && model.Id == 0)
        {
            return Forbid();
        }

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
    public async Task<IActionResult> AsiSil(int id, int? evcilHayvanId)
    {
        var deleted = await evcilHayvanServisi.AsiSilAsync(id, KullaniciId, AktifRol);
        TempData[deleted ? "Bilgi" : "Hata"] = deleted
            ? "Aşı kaydı silindi."
            : "Aşı kaydı bulunamadı veya bu kaydı silme yetkiniz yok.";
        return RedirectToAction(nameof(Asilar), new { evcilHayvanId });
    }

    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string AktifRol =>
        User.IsInRole(KullaniciRolleri.Admin) ? KullaniciRolleri.Admin
        : User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciRolleri.Veteriner
        : KullaniciRolleri.Uye;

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
