using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class VeterinerController(
    IVeterinerServisi veterinerServisi,
    IKlinikServisi klinikServisi) : Controller
{
    // Arama ve sayfa numarasına göre veterinerleri listeler; arama bilgisini ViewData ile bu görünüme taşır.
    public async Task<IActionResult> Index(string? arama, int page = 1, CancellationToken cancellationToken = default)
    {
        var veterinerler = await veterinerServisi.SayfaliListeleAsync(
            !User.IsInRole("Admin"), arama, page, cancellationToken);
        ViewData["Arama"] = arama;
        return View(veterinerler);
    }

    // Adresteki veteriner id'sini bulur; detaylarla beraber oturum sahibinin düzenleme yetkilerini de gönderir.
    public async Task<IActionResult> Detay(int id)
    {
        var veteriner = await veterinerServisi.GetirAsync(id);
        if (veteriner is null || (!veteriner.AktifMi && !User.IsInRole("Admin")))
        {
            return NotFound();
        }

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var yetkiliVeteriner = await veterinerServisi.YetkiliVeterineriGetirAsync(
            id, kullaniciId, User.IsInRole("Admin"));
        return View(new VeterinerDetayViewModel
        {
            Veteriner = veteriner,
            Musaitlikler = (await veterinerServisi.MusaitlikleriListeleAsync(id)).ToList(),
            MusaitlikDuzenleyebilir = User.IsInRole("Admin")
                || (User.IsInRole("Veteriner") && yetkiliVeteriner is not null),
            ProfilDuzenleyebilir = User.IsInRole("Admin")
        });
    }

    [Authorize(Roles = "Admin")]
    // Yeni veteriner formunu açar ve seçim alanlarını doldurur.
    public async Task<IActionResult> Olustur()
    {
        var model = new VeterinerFormViewModel();
        await FormSecenekleriniDoldurAsync(model);
        return View("Form", model);
    }

    [Authorize(Roles = "Admin")]
    // GET isteğindeki veteriner id'sini kullanıp düzenleme formunu mevcut bilgilerle hazırlar.
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await veterinerServisi.GetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlani = veteriner.UzmanlikAlani,
            Biyografi = veteriner.Biyografi,
            KlinikId = veteriner.KlinikId,
            UygulamaKullanicisiId = veteriner.UygulamaKullanicisiId,
            AktifMi = veteriner.AktifMi
        };
        await FormSecenekleriniDoldurAsync(model, veteriner.UygulamaKullanicisiId);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    // Form verisini ViewModel olarak alır; geçerliyse entity'ye aktarır, kaydedip detay sayfasına yönlendirir.
    public async Task<IActionResult> Kaydet(VeterinerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FormSecenekleriniDoldurAsync(model, model.UygulamaKullanicisiId);
            return View("Form", model);
        }

        try
        {
            var veteriner = new Veteriner
            {
                Id = model.Id,
                AdSoyad = model.AdSoyad.Trim(),
                UzmanlikAlani = model.UzmanlikAlani.Trim(),
                Biyografi = model.Biyografi?.Trim(),
                KlinikId = model.KlinikId!.Value,
                UygulamaKullanicisiId = model.UygulamaKullanicisiId,
                AktifMi = model.AktifMi
            };
            await veterinerServisi.KaydetAsync(veteriner);
            return RedirectToAction(nameof(Detay), new { id = veteriner.Id });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            await FormSecenekleriniDoldurAsync(model, model.UygulamaKullanicisiId);
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    // POST id'siyle veteriner kaydını siler; işlem sonucunu TempData üzerinden liste sayfasında gösterir.
    public async Task<IActionResult> Sil(int id)
    {
        try
        {
            await veterinerServisi.SilAsync(id);
            TempData["Bilgi"] = "Veteriner profili silindi.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Hata"] = exception.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    // Id ile veterinerin çalışma saatlerini getirir; yalnızca o veteriner veya yönetici düzenleyebilir.
    public async Task<IActionResult> Musaitlik(int id)
    {
        var veteriner = await YetkiliVeterineriGetirAsync(id);
        if (veteriner is null)
        {
            return Forbid();
        }

        return View(new VeterinerMusaitlikFormViewModel
        {
            VeterinerId = id,
            VeterinerAdi = veteriner.AdSoyad,
            Kayitlar = (await veterinerServisi.MusaitlikleriListeleAsync(id)).ToList(),
            GunSecenekleri = GunSecenekleriniGetir()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    // Formdaki gün/saat bilgisini alıp müsaitlik kaydı ekler; çakışma varsa formu hata ile tekrar gösterir.
    public async Task<IActionResult> MusaitlikEkle(int id, VeterinerMusaitlikFormViewModel model)
    {
        var veteriner = await YetkiliVeterineriGetirAsync(id);
        if (veteriner is null)
        {
            return Forbid();
        }

        if (ModelState.IsValid)
        {
            var kaydedildi = await veterinerServisi.MusaitlikEkleAsync(new VeterinerMusaitlik
            {
                VeterinerId = id,
                Gun = model.Gun,
                BaslangicSaati = model.BaslangicSaati,
                BitisSaati = model.BitisSaati,
                NobetciMi = model.NobetciMi
            });
            if (kaydedildi)
            {
                return RedirectToAction(nameof(Musaitlik), new { id });
            }

            ModelState.AddModelError(string.Empty,
                "Saat aralığı klinik çalışma saatleri dışında veya mevcut müsaitlikle çakışıyor.");
        }

        model.VeterinerId = id;
        model.VeterinerAdi = veteriner.AdSoyad;
        model.Kayitlar = (await veterinerServisi.MusaitlikleriListeleAsync(id)).ToList();
        model.GunSecenekleri = GunSecenekleriniGetir();
        return View("Musaitlik", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    // Veteriner id'si ve müsaitlik id'siyle kaydı pasife alır, ardından müsaitlik sayfasına yönlendirir.
    public async Task<IActionResult> MusaitlikPasifeAl(int id, int musaitlikId)
    {
        if (await YetkiliVeterineriGetirAsync(id) is null)
        {
            return Forbid();
        }

        await veterinerServisi.MusaitlikPasifeAlAsync(musaitlikId, id);
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    // İstekteki oturum bilgisiyle id'ye ait veterinerin bu kullanıcı tarafından düzenlenip düzenlenemeyeceğini bulur.
    private async Task<Veteriner?> YetkiliVeterineriGetirAsync(int id)
    {
        return await veterinerServisi.YetkiliVeterineriGetirAsync(
            id,
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            User.IsInRole("Admin"));
    }

    // Formun klinik ve veteriner hesabı açılır listelerini doldurur; mevcut hesap id'si düzenlemede listede tutulur.
    private async Task FormSecenekleriniDoldurAsync(VeterinerFormViewModel model, string? mevcutHesapId = null)
    {
        var klinikler = await klinikServisi.ListeleAsync(true);
        model.Klinikler = klinikler.Select(item => new SelectListItem(item.Ad, item.Id.ToString())).ToList();
        var hesaplar = await veterinerServisi.VeterinerHesaplariniListeleAsync(mevcutHesapId);
        model.VeterinerHesaplari = hesaplar
            .Select(item => new SelectListItem($"{item.Ad} {item.Soyad} ({item.Email})", item.Id))
            .ToList();
    }

    // Ekranda Türkçe görünen gün adlarını, uygulamanın kullandığı gün değerleriyle eşleştirir.
    private static List<SelectListItem> GunSecenekleriniGetir() =>
        new()
        {
            new("Pazar", "Sunday"),
            new("Pazartesi", "Monday"),
            new("Salı", "Tuesday"),
            new("Çarşamba", "Wednesday"),
            new("Perşembe", "Thursday"),
            new("Cuma", "Friday"),
            new("Cumartesi", "Saturday")
        };
}
