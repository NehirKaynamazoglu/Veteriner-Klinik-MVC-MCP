using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner + "," + KullaniciRolleri.Uye)]
public class RandevuController(
    IRandevuServisi randevuServisi,
    IEvcilHayvanServisi evcilHayvanServisi,
    IVeterinerServisi veterinerServisi,
    IHizmetServisi hizmetServisi) : Controller
{
    public async Task<IActionResult> Index(string? arama)
    {
        var randevular = await randevuServisi.ListeleAsync(KullaniciId, AktifRol);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            randevular = randevular.Where(randevu =>
                randevu.EvcilHayvan.Ad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || randevu.EvcilHayvan.Sahip.Ad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || randevu.EvcilHayvan.Sahip.Soyad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || randevu.Veteriner.AdSoyad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || randevu.Hizmet.Ad.Contains(arama, StringComparison.OrdinalIgnoreCase)
                || randevu.Durum.ToString().Contains(arama, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewData["Arama"] = arama;
        return View(randevular);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await randevuServisi.GetirAsync(id, KullaniciId, AktifRol);
        if (randevu is null)
        {
            return NotFound();
        }

        return View(new RandevuDetayViewModel
        {
            Randevu = randevu,
            YoneticiMi = User.IsInRole(KullaniciRolleri.Admin),
            VeterinerMi = User.IsInRole(KullaniciRolleri.Veteriner),
            Id = randevu.Id,
            MuayeneNotu = randevu.MuayeneNotu
        });
    }

    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Uye)]
    public async Task<IActionResult> Olustur()
    {
        var model = new RandevuFormViewModel();
        await SecenekleriDoldurAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Uye)]
    public async Task<IActionResult> Kaydet(RandevuFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var saved = await randevuServisi.OlusturAsync(
                model.EvcilHayvanId!.Value,
                model.VeterinerId!.Value,
                model.HizmetId!.Value,
                model.BaslangicZamani,
                model.Sikayet,
                KullaniciId,
                User.IsInRole(KullaniciRolleri.Admin));
            if (saved)
            {
                TempData["Bilgi"] = "Randevu isteğiniz oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty,
                "Seçilen saat uygun değil veya hayvan, veteriner ve hizmet eşleşmesi geçersiz.");
        }

        await SecenekleriDoldurAsync(model);
        return View("Form", model);
    }

    [HttpGet]
    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Uye)]
    public async Task<IActionResult> VeterinerSecenekleri(int hizmetId)
    {
        var veterinarians = await veterinerServisi.HizmeteGoreListeleAsync(hizmetId);
        return Json(veterinarians.Select(item => new { id = item.Id, ad = item.AdSoyad }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumGuncelle(RandevuDurumGuncelleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await Detay(model.Id);
        }

        var success = await randevuServisi.DurumGuncelleAsync(
            model.Id, model.YeniDurum, KullaniciId, AktifRol, model.MuayeneNotu);
        TempData[success ? "Bilgi" : "Hata"] = success
            ? "Randevu durumu güncellendi."
            : "Bu randevuda seçilen durum değişikliğine izin verilmiyor.";
        return RedirectToAction(nameof(Detay), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner)]
    public async Task<IActionResult> MuayeneNotuKaydet(RandevuDurumGuncelleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await Detay(model.Id);
        }

        var saved = await randevuServisi.MuayeneNotuGuncelleAsync(
            model.Id, model.MuayeneNotu, KullaniciId, AktifRol);
        TempData[saved ? "Bilgi" : "Hata"] = saved
            ? "Muayene notu kaydedildi."
            : "Muayene notu yalnızca tamamlanmış ve yetkiniz dahilindeki randevularda güncellenebilir.";
        return RedirectToAction(nameof(Detay), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = KullaniciRolleri.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        try
        {
            await randevuServisi.SilAsync(id);
            TempData["Bilgi"] = "Randevu silindi.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Hata"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private string KullaniciId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış kullanıcının kimliği bulunamadı.");

    private string AktifRol =>
        User.IsInRole(KullaniciRolleri.Admin) ? KullaniciRolleri.Admin
        : User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciRolleri.Veteriner
        : KullaniciRolleri.Uye;

    private async Task SecenekleriDoldurAsync(RandevuFormViewModel model)
    {
        var ownerId = User.IsInRole(KullaniciRolleri.Admin) ? null : KullaniciId;
        var pets = await evcilHayvanServisi.HayvanlariListeleAsync(ownerId);
        var services = await hizmetServisi.ListeleAsync(true);
        var veterinarians = model.HizmetId.HasValue
            ? await veterinerServisi.HizmeteGoreListeleAsync(model.HizmetId.Value)
            : [];
        model.EvcilHayvanlar = pets.Select(item =>
            new SelectListItem($"{item.Ad} — {item.Sahip.Ad} {item.Sahip.Soyad}", item.Id.ToString())).ToList();
        model.Veterinerler = veterinarians.Select(item =>
            new SelectListItem($"{item.AdSoyad} — {item.UzmanlikAlani}", item.Id.ToString())).ToList();
        model.Hizmetler = services.Select(item =>
            new SelectListItem($"{item.Ad} ({item.SureDakika} dk, {item.Ucret:N2} TL)", item.Id.ToString())).ToList();
    }
}
