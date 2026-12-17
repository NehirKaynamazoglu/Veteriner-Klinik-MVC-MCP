using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class HizmetController(IHizmetServisi hizmetServisi) : Controller
{
    // Arama ve page adres parametreleriyle hizmet listesini getirir; ViewData arama metnini bu görünüm isteğine taşır.
    public async Task<IActionResult> Index(string? arama, int page = 1, CancellationToken cancellationToken = default)
    {
        var hizmetler = await hizmetServisi.SayfaliListeleAsync(
            !User.IsInRole("Admin"), arama, page, cancellationToken);
        ViewData["Arama"] = arama;
        return View(hizmetler);
    }

    // Adresteki hizmet id'sini bulup detayını gösterir; bulunmayan veya gizli kayıt için 404 döner.
    public async Task<IActionResult> Detay(int id)
    {
        var hizmet = await hizmetServisi.GetirAsync(id);
        return hizmet is null || (!hizmet.AktifMi && !User.IsInRole("Admin"))
            ? NotFound()
            : View(hizmet);
    }

    [Authorize(Roles = "Admin")]
    // Yönetici için yeni hizmet formunu açar; form alanları ayrı bir ViewModel'de tutulur.
    public IActionResult Olustur() => View("Form", new HizmetFormViewModel());

    [Authorize(Roles = "Admin")]
    // GET isteğindeki hizmet id'siyle kaydı bulup düzenleme formunu doldurur.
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
    // POST formunu ViewModel'e bağlar; doğrulama başarılıysa entity oluşturup kaydeder ve detayına yönlendirir.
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
    // POST ile id üzerinden hizmeti siler; sonucu TempData ile yönlendirme sonrasındaki sayfaya aktarır.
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
