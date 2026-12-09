using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = KullaniciRolleri.Admin)]
public class KullaniciController(
    IKullaniciYonetimServisi kullaniciServisi,
    IKlinikServisi klinikServisi) : Controller
{
    public async Task<IActionResult> Index(string? arama)
    {
        var users = await kullaniciServisi.ListeleAsync();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            users = users.Where(user =>
                Eslesiyor(user.Ad, arama)
                || Eslesiyor(user.Soyad, arama)
                || Eslesiyor(user.Eposta, arama)).ToList();
        }

        ViewData["Arama"] = arama;
        return View(users);
    }

    public async Task<IActionResult> Olustur()
    {
        var model = new KullaniciYonetimFormViewModel();
        await SecenekleriDoldurAsync(model);
        return View("Form", model);
    }

    public async Task<IActionResult> Duzenle(string id)
    {
        var user = await kullaniciServisi.GetirAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var model = new KullaniciYonetimFormViewModel
        {
            Id = user.Id,
            Ad = user.Ad,
            Soyad = user.Soyad,
            Eposta = user.Eposta,
            Telefon = user.Telefon,
            Rol = user.Rol,
            KlinikId = user.KlinikId,
            UzmanlikAlani = user.UzmanlikAlani
        };
        await SecenekleriDoldurAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(KullaniciYonetimFormViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.Id))
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View("Form", model);
        }

        try
        {
            await kullaniciServisi.OlusturAsync(
                model.Ad, model.Soyad, model.Eposta, model.Telefon, model.Rol,
                model.GeciciParola!, model.KlinikId, model.UzmanlikAlani);
            TempData["Bilgi"] = "Kullanıcı başarıyla oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await SecenekleriDoldurAsync(model);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kaydet(KullaniciYonetimFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Id))
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View("Form", model);
        }

        try
        {
            await kullaniciServisi.KaydetAsync(
                model.Id!, model.Ad, model.Soyad, model.Eposta, model.Telefon,
                model.Rol, model.KlinikId, model.UzmanlikAlani);
            TempData["Bilgi"] = "Kullanıcı bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await SecenekleriDoldurAsync(model);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest();
        }

        var aktifKullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(aktifKullaniciId))
        {
            return Forbid();
        }

        try
        {
            await kullaniciServisi.SilAsync(id, aktifKullaniciId);
            TempData["Bilgi"] = "Kullanıcı silindi.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Hata"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task SecenekleriDoldurAsync(KullaniciYonetimFormViewModel model)
    {
        model.Roller =
        [
            new SelectListItem("Yönetici", KullaniciRolleri.Admin),
            new SelectListItem("Veteriner", KullaniciRolleri.Veteriner),
            new SelectListItem("Üye", KullaniciRolleri.Uye)
        ];
        var klinikler = await klinikServisi.ListeleAsync(true);
        model.Klinikler = klinikler.Select(item => new SelectListItem(item.Ad, item.Id.ToString())).ToList();
    }

    private static bool Eslesiyor(string? deger, string arama) =>
        deger?.Contains(arama, StringComparison.OrdinalIgnoreCase) == true;
}
