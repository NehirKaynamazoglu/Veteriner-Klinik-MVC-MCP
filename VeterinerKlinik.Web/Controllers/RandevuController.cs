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
    // Arama ve sayfa numarasıyla kullanıcının görebildiği randevuları listeler.
    // ViewData arama metnini yalnızca bu sayfa isteğinde görünümde tutar.
    public async Task<IActionResult> Index(
        string? arama, int page = 1, CancellationToken cancellationToken = default)
    {
        var randevular = await randevuServisi.SayfaliListeleAsync(
            KullaniciId, AktifRol, arama, page, cancellationToken);
        ViewData["Arama"] = arama;
        return View(randevular);
    }

    // Adresteki randevu id'sini bulup ayrıntılarını ve kullanıcının işlem yetkilerini görünüm modeline koyar.
    public async Task<IActionResult> Detay(int id, CancellationToken cancellationToken = default)
    {
        var randevu = await randevuServisi.GetirAsync(id, KullaniciId, AktifRol, cancellationToken);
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

    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner + "," + KullaniciRolleri.Uye)]
    // Yeni randevu formunu açar ve hayvan, veteriner, hizmet listelerini doldurur.
    public async Task<IActionResult> Olustur()
    {
        var model = new RandevuFormViewModel();
        await SecenekleriDoldurAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner + "," + KullaniciRolleri.Uye)]
    // Form alanları ViewModel'e bağlanır; doğrulama ve randevu kuralları uygunsa kaydedip listeye yönlendirir.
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
                AktifRol,
                HttpContext.RequestAborted);
            if (saved)
            {
                TempData["Bilgi"] = "Randevu isteğiniz oluşturuldu.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty,
                "Randevu oluşturulamadı. Seçilen saat müsait olmayabilir (çakışma veya çalışma saatleri dışında) ya da evcil hayvan, veteriner ve hizmet seçimi geçersiz. Seçimlerinizi ve randevu saatini kontrol edip yeniden deneyin.");
        }

        await SecenekleriDoldurAsync(model);
        return View("Form", model);
    }

    [HttpGet]
    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner + "," + KullaniciRolleri.Uye)]
    // GET isteğindeki hizmet id'sine uygun veterinerleri JSON olarak döndürür; form seçimlerini yenilemekte kullanılır.
    public async Task<IActionResult> VeterinerSecenekleri(int hizmetId)
    {
        var veterinarians = await veterinerServisi.HizmeteGoreListeleAsync(
            hizmetId, User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciId : null);
        return Json(veterinarians.Select(item => new { id = item.Id, ad = item.AdSoyad }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // POST formundaki id ve yeni durumu servise iletir; mesajı TempData'ya koyup randevu detayına yönlendirir.
    public async Task<IActionResult> DurumGuncelle(RandevuDurumGuncelleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await Detay(model.Id);
        }

        var result = await randevuServisi.DurumGuncelleAsync(
            model.Id, model.YeniDurum, KullaniciId, AktifRol, model.MuayeneNotu);
        TempData[result.Basarili ? "Bilgi" : "Hata"] = result.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner)]
    // Tamamlanmış randevunun muayene notunu form modelinden alıp günceller ve sonuç mesajıyla detaya döner.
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
    // Yönetici POST isteğindeki randevu id'sini siler; mesajı yönlendirme sonrası göstermek için TempData kullanır.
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

    // Kullanıcı id'si ve rolü servislerin randevu erişimini doğru sınırlaması için kullanılır.
    private string KullaniciId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Oturum açmış kullanıcının kimliği bulunamadı.");

    private string AktifRol =>
        User.IsInRole(KullaniciRolleri.Admin) ? KullaniciRolleri.Admin
        : User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciRolleri.Veteriner
        : KullaniciRolleri.Uye;

    // Formu yeniden gösterirken seçilebilir hayvan, hizmet ve uygun veteriner seçeneklerini yükler.
    private async Task SecenekleriDoldurAsync(RandevuFormViewModel model)
    {
        var pets = await evcilHayvanServisi.HayvanlariListeleAsync(KullaniciId, AktifRol);
        var services = await hizmetServisi.ListeleAsync(true);
        var veterinarians = model.HizmetId.HasValue
            ? await veterinerServisi.HizmeteGoreListeleAsync(
                model.HizmetId.Value, User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciId : null)
            : [];
        model.EvcilHayvanlar = pets.Select(item =>
            new SelectListItem($"{item.Ad} — {item.Sahip.Ad} {item.Sahip.Soyad}", item.Id.ToString())).ToList();
        model.Veterinerler = veterinarians.Select(item =>
            new SelectListItem($"{item.AdSoyad} — {item.UzmanlikAlani}", item.Id.ToString())).ToList();
        model.Hizmetler = services.Select(item =>
            new SelectListItem($"{item.Ad} ({item.SureDakika} dk, {item.Ucret:N2} TL)", item.Id.ToString())).ToList();
    }
}
