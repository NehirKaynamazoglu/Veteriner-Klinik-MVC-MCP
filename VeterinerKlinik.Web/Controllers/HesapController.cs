using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

public class HesapController(
    UserManager<UygulamaKullanicisi> userManager,
    SignInManager<UygulamaKullanicisi> signInManager)
    : Controller
{
    [HttpGet]
    // GET giriş sayfasını açar; returnUrl adresi girişten sonra dönülecek sayfayı taşır.
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new GirisViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // POST formunu GirisViewModel'e bağlar, bilgileri kontrol eder ve başarılıysa güvenli dönüş adresine gider.
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user, model.Parola, model.BeniHatirla, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok sayıda hatalı giriş nedeniyle hesabınız geçici olarak kilitlendi.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "E-posta veya parola hatalı.");
        }

        return View(model);
    }

    [HttpGet]
    // Kayıt formunu açar; zaten oturum açmış kişiyi ana sayfaya yönlendirir.
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new KayitViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // POST ile formdan gelen bilgileri yeni kullanıcı hesabına çevirir; başarılı işlemden sonra ana sayfaya gider.
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new UygulamaKullanicisi
        {
            UserName = model.Email,
            Email = model.Email,
            Ad = model.Ad,
            Soyad = model.Soyad
        };

        var createResult = await userManager.CreateAsync(user, model.Parola);
        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult);
            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, KullaniciRolleri.Uye);
        if (!roleResult.Succeeded)
        {
            var deleteResult = await userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Kullanıcı rolü atanamadı ve oluşturulan hesap temizlenemedi: {string.Join("; ", deleteResult.Errors.Select(error => error.Description))}");
            }

            AddIdentityErrors(roleResult);
            return View(model);
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    // Oturumu kapatır ve ana sayfaya yönlendirir; form tokenı isteğin güvenliğini destekler.
    public async Task<IActionResult> Cikis()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    // Yetkisi olmayan kullanıcıya erişim açıklaması sayfasını gösterir.
    public IActionResult ErisimEngellendi() => View();

    // Identity'den gelen hesap hatalarını formda gösterilebilecek hata listesine ekler.
    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
