using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class HizmetController(IHizmetServisi hizmetServisi) : Controller
{
    public async Task<IActionResult> Index(string? arama)
    {
        var hizmetler = await hizmetServisi.ListeleAsync(!User.IsInRole("Admin"));
        if (!string.IsNullOrWhiteSpace(arama))
        {
            hizmetler = hizmetler.Where(hizmet =>
                hizmet.Ad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || (hizmet.Aciklama?.Contains(arama, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        ViewData["Arama"] = arama;
        return View(hizmetler);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hizmet = await hizmetServisi.GetirAsync(id);
        return hizmet is null || (!hizmet.AktifMi && !User.IsInRole("Admin"))
            ? NotFound()
            : View(hizmet);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Olustur() => View("Form", new HizmetFormViewModel());

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await hizmetServisi.GetirAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        return View("Form", new HizmetFormViewModel
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            AktifMi = hizmet.AktifMi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Kaydet(HizmetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        try
        {
            var hizmet = new Hizmet
            {
                Id = model.Id,
                Ad = model.Ad.Trim(),
                Aciklama = model.Aciklama?.Trim(),
                SureDakika = model.SureDakika,
                Ucret = model.Ucret,
                AktifMi = model.AktifMi
            };
            await hizmetServisi.KaydetAsync(hizmet);
            return RedirectToAction(nameof(Detay), new { id = hizmet.Id });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Sil(int id)
    {
        try
        {
            await hizmetServisi.SilAsync(id);
            TempData["Bilgi"] = "Hizmet silindi.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Hata"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
