using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class KlinikController(IKlinikServisi klinikServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var klinikler = await klinikServisi.ListeleAsync(!User.IsInRole("Admin"));
        return View(klinikler);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id);
        return klinik is null || (!klinik.AktifMi && !User.IsInRole("Admin"))
            ? NotFound()
            : View(klinik);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Olustur() => View("Form", new KlinikFormViewModel());

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id);
        if (klinik is null)
        {
            return NotFound();
        }

        return View("Form", new KlinikFormViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati,
            AktifMi = klinik.AktifMi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Kaydet(KlinikFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        try
        {
            var klinik = new Klinik
            {
                Id = model.Id,
                Ad = model.Ad.Trim(),
                Adres = model.Adres.Trim(),
                Telefon = model.Telefon.Trim(),
                AcilisSaati = model.AcilisSaati,
                KapanisSaati = model.KapanisSaati,
                AktifMi = model.AktifMi
            };
            await klinikServisi.KaydetAsync(klinik);
            return RedirectToAction(nameof(Detay), new { id = klinik.Id });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            return View("Form", model);
        }
    }
}
