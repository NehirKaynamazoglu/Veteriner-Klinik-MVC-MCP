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
    public async Task<IActionResult> Index() => View(await kullaniciServisi.ListeleAsync());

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
    public async Task<IActionResult> Kaydet(KullaniciYonetimFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View("Form", model);
        }

        try
        {
            await kullaniciServisi.KaydetAsync(
                model.Id, model.Ad, model.Soyad, model.Eposta, model.Telefon,
                model.Rol, model.KlinikId, model.UzmanlikAlani);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await SecenekleriDoldurAsync(model);
            return View("Form", model);
        }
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
}
