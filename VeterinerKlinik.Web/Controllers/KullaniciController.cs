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
    // Arama metni ve sayfa numarasıyla kullanıcıları listeler; ViewData arama kutusunu bu istekte doldurur.
    public async Task<IActionResult> Index(string? arama, int page = 1, CancellationToken cancellationToken = default)
    {
        var users = await kullaniciServisi.SayfaliListeleAsync(arama, page, cancellationToken);
        ViewData["Arama"] = arama;
        return View(users);
    }

    // Yeni kullanıcı formunu açar ve rol/klinik seçimlerini doldurur.
    public async Task<IActionResult> Olustur()
    {
        var model = new KullaniciYonetimFormViewModel();
        await SecenekleriDoldurAsync(model);
        return View("Form", model);
    }

    // Adresteki kullanıcı id'sini bulur, kullanıcı bilgilerini ve form seçeneklerini düzenleme için hazırlar.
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
    // POST formundan gelen kullanıcı bilgileriyle hesap oluşturur; doğrulama ve kayıt başarılıysa listeye yönlendirir.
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
    // POST formunu mevcut kullanıcı hesabına uygular; işlem sonunda listeye gider veya hata mesajını formda gösterir.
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
    // Id ile kullanıcıyı siler; aktif kullanıcının id'si, kendi hesabının silinmesini engellemek için servise gider.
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

    // Formdaki rol ve aktif klinik seçimlerini servislerden alıp ViewModel'e ekler.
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
