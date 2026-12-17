using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class KlinikController(IKlinikServisi klinikServisi) : Controller
{
    // Arama ve sayfa numarasına göre klinikleri listeler; ViewData arama bilgisini bu istekte görünümde tutar.
    public async Task<IActionResult> Index(string? arama, int page = 1, CancellationToken cancellationToken = default)
    {
        var klinikler = await klinikServisi.SayfaliListeleAsync(
            !User.IsInRole("Admin"), arama, page, cancellationToken);
        ViewData["Arama"] = arama;
        return View(klinikler);
    }

    // Adresteki id ile kliniği arar; bulunamazsa veya erişime kapalıysa 404 döndürür.
    public async Task<IActionResult> Detay(int id)
    {
        var klinik = await klinikServisi.GetirAsync(id);
        return klinik is null || (!klinik.AktifMi && !User.IsInRole("Admin"))
            ? NotFound()
            : View(klinik);
    }

    [Authorize(Roles = "Admin")]
    // Yönetici için yeni klinik giriş formunu açar.
    public IActionResult Olustur() => View("Form", new KlinikFormViewModel());

    [Authorize(Roles = "Admin")]
    // GET isteğindeki id'ye ait klinik bilgilerini formda düzenlenmek üzere hazırlar.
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
    // Form verisini ViewModel olarak alır; geçerliyse entity'ye aktarır, kaydeder ve detay sayfasına yönlendirir.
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    // POST id'siyle kliniği silmeyi dener; TempData sonucu yönlendirme sonrasına taşır.
    public async Task<IActionResult> Sil(int id)
    {
        try
        {
            await klinikServisi.SilAsync(id);
            TempData["Bilgi"] = "Klinik silindi.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Hata"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
