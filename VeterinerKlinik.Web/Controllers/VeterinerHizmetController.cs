using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner)]
public class VeterinerHizmetController(IVeterinerHizmetTalepServisi talepServisi) : Controller
{
    [Authorize(Roles = KullaniciRolleri.Veteriner)]
    // Veterinerin kendi hizmet taleplerini ve talep edebileceği hizmetleri gösterir.
    public async Task<IActionResult> Taleplerim()
    {
        var model = new VeterinerHizmetTalepViewModel();
        await SayfaBilgileriniDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = KullaniciRolleri.Veteriner)]
    // POST formundaki hizmet id'siyle talep oluşturur; başarılı olunca PRG mantığıyla talepler sayfasına döner.
    public async Task<IActionResult> TalepOlustur(VeterinerHizmetTalepViewModel model)
    {
        if (ModelState.IsValid)
        {
            var created = await talepServisi.TalepOlusturAsync(KullaniciId, model.HizmetId!.Value);
            if (created)
            {
                TempData["Bilgi"] = "Hizmet talebiniz yönetici onayına gönderildi.";
                return RedirectToAction(nameof(Taleplerim));
            }

            ModelState.AddModelError(string.Empty, "Hizmet talebi oluşturulamadı. Seçiminizi kontrol edin.");
        }

        await SayfaBilgileriniDoldurAsync(model);
        return View("Taleplerim", model);
    }

    [Authorize(Roles = KullaniciRolleri.Admin)]
    // Yöneticiye onay bekleyen hizmet taleplerini gösterir.
    public async Task<IActionResult> Yonetim() =>
        View(await talepServisi.BekleyenTalepleriListeleAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = KullaniciRolleri.Admin)]
    // Id ve onayla parametreleriyle talebi karara bağlar; sonucu TempData ile yönetim sayfasına taşır.
    public async Task<IActionResult> KararVer(int id, bool onayla)
    {
        var saved = await talepServisi.TalepKarariniVerAsync(id, onayla);
        TempData[saved ? "Bilgi" : "Hata"] = saved
            ? onayla ? "Hizmet talebi onaylandı." : "Hizmet talebi reddedildi."
            : "Talep artık beklemede değil veya ilişkili hizmet/veteriner aktif değil.";
        return RedirectToAction(nameof(Yonetim));
    }

    // Oturumdaki veterinerin hesabı, yalnızca kendi hizmet taleplerini listeleyip oluşturmak için kullanılır.
    private string KullaniciId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış kullanıcının kimliği bulunamadı.");

    // Form seçenekleriyle veterinerin mevcut taleplerini birlikte ViewModel'e ekler.
    private async Task SayfaBilgileriniDoldurAsync(VeterinerHizmetTalepViewModel model)
    {
        var services = await talepServisi.TalepEdilebilirHizmetleriListeleAsync(KullaniciId);
        model.Hizmetler = services
            .Select(item => new SelectListItem(item.Ad, item.Id.ToString()))
            .ToList();
        model.Taleplerim = await talepServisi.VeterinerTalepleriniListeleAsync(KullaniciId);
    }
}
