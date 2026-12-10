using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Uye)]
public class EvcilHayvanController(IEvcilHayvanServisi evcilHayvanServisi) : Controller
{
    public async Task<IActionResult> Index(string? arama)
    {
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        var hayvanlar = await evcilHayvanServisi.HayvanlariListeleAsync(sahipId);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            hayvanlar = hayvanlar.Where(hayvan =>
                hayvan.Ad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || hayvan.Tur.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || (hayvan.Irk?.Contains(arama, StringComparison.OrdinalIgnoreCase) ?? false)
                || hayvan.Sahip.Ad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || hayvan.Sahip.Soyad.Contains(arama, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewData["Arama"] = arama;
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        var hayvan = await evcilHayvanServisi.HayvanGetirAsync(id, sahipId);
        return hayvan is null
            ? NotFound()
            : View(new EvcilHayvanDetayViewModel
            {
                Hayvan = hayvan,
                YoneticiMi = User.IsInRole(KullaniciRolleri.Admin)
            });
    }

    public IActionResult Olustur()
    {
        var model = new EvcilHayvanFormViewModel
        {
            SahipId = KullaniciId ?? string.Empty
        };
        return View("Form", model);
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        var hayvan = await evcilHayvanServisi.HayvanGetirAsync(id, sahipId);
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
        var isAdmin = User.IsInRole(KullaniciRolleri.Admin);
        var ownerId = isAdmin ? model.SahipId : KullaniciId;
        model.SahipId = ownerId ?? string.Empty;
        if (!ModelState.IsValid)
        {
            await FormSecenekleriniDoldurAsync(model, ownerId);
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
            }, model.Foto, isAdmin ? null : ownerId);
            if (!saved)
            {
                ModelState.AddModelError(string.Empty,
                    "Hayvan kaydı kaydedilemedi. Sahip seçimini ve kayıt yetkinizi kontrol edin.");
                await FormSecenekleriniDoldurAsync(model, ownerId);
                return View("Form", model);
            }

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidDataException exception)
        {
            ModelState.AddModelError(nameof(model.Foto), exception.Message);
            await FormSecenekleriniDoldurAsync(model, ownerId);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        try
        {
            await evcilHayvanServisi.SilAsync(id, sahipId);
            TempData["Bilgi"] = "Evcil hayvan kaydı silindi.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Hata"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Asilar(int? evcilHayvanId)
    {
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        if (evcilHayvanId.HasValue
            && await evcilHayvanServisi.HayvanGetirAsync(evcilHayvanId.Value, sahipId) is null)
        {
            return NotFound();
        }

        ViewData["EvcilHayvanId"] = evcilHayvanId;
        return View(await evcilHayvanServisi.AsilariListeleAsync(sahipId, evcilHayvanId));
    }

    public async Task<IActionResult> AsiOlustur(int? evcilHayvanId)
    {
        var model = new AsiKaydiFormViewModel
        {
            EvcilHayvanId = evcilHayvanId
        };
        await AsiSecenekleriniDoldurAsync(model);
        return View("AsiForm", model);
    }

    public async Task<IActionResult> AsiDuzenle(int id)
    {
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        var asi = await evcilHayvanServisi.AsiGetirAsync(id, sahipId);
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
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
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
            }, sahipId);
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

    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);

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

    private async Task FormSecenekleriniDoldurAsync(EvcilHayvanFormViewModel model, string? sahipId)
    {
        await SahipSecenekleriniDoldurAsync(model);
        if (model.Id > 0)
        {
            var existingPet = await evcilHayvanServisi.HayvanGetirAsync(model.Id, sahipId);
            model.MevcutFotoYolu = existingPet?.FotoYolu;
        }
    }

    private async Task AsiSecenekleriniDoldurAsync(AsiKaydiFormViewModel model)
    {
        var sahipId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        var pets = await evcilHayvanServisi.HayvanlariListeleAsync(sahipId);
        var veterinarians = await evcilHayvanServisi.AktifVeterinerleriListeleAsync();
        model.EvcilHayvanlar = pets.Select(item =>
            new SelectListItem($"{item.Ad} ({item.Sahip.Ad} {item.Sahip.Soyad})", item.Id.ToString())).ToList();
        model.Veterinerler = veterinarians.Select(item =>
            new SelectListItem(item.AdSoyad, item.Id.ToString())).ToList();
    }
}
