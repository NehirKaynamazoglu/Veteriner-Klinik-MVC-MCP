using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class HomeController(
    IKlinikServisi klinikServisi,
    IHizmetServisi hizmetServisi) : Controller
{
    // Ana sayfada gösterilecek klinik ve hizmet bilgilerini toplar, ekrana uygun ViewModel'e dönüştürür.
    public async Task<IActionResult> Index()
    {
        var clinic = (await klinikServisi.ListeleAsync(aktifler: true))
            .OrderBy(item => item.Id)
            .FirstOrDefault();
        var services = await hizmetServisi.ListeleAsync(aktifler: true);

        var serviceViewModels = services
            .Select(item => new HizmetOzetViewModel
            {
                Ad = item.Ad,
                Aciklama = item.Aciklama ?? "Detaylı bilgi için kliniğimizle iletişime geçin.",
                SureDakika = item.SureDakika,
                UcretGosterimi = item.Ucret.ToString("C0", CultureInfo.GetCultureInfo("tr-TR"))
            })
            .ToList();

        var viewModel = new AnaSayfaViewModel
        {
            Klinik = clinic is null
                ? new KlinikOzetViewModel()
                : new KlinikOzetViewModel
                {
                    Ad = clinic.Ad,
                    Adres = clinic.Adres,
                    Telefon = clinic.Telefon,
                    TelefonBaglantisi = new string(clinic.Telefon.Where(char.IsDigit).ToArray()),
                    AcilisSaati = clinic.AcilisSaati.ToString("HH:mm"),
                    KapanisSaati = clinic.KapanisSaati.ToString("HH:mm")
                },
            Hizmetler = serviceViewModels,
            KullaniciOturumAcik = User.Identity?.IsAuthenticated == true,
            KullaniciAdi = User.Identity?.Name ?? string.Empty,
            KullaniciRolEtiketi = GetRoleLabel(),
            KullaniciRolBilgilendirmesi = GetRoleDescription()
        };

        return View(viewModel);
    }

    // Gizlilik bilgilendirme sayfasını açar.
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    // Uygun bir sayfa bulunamadığında ziyaretçiye gösterilen sayfayı döndürür.
    public IActionResult SayfaBulunamadi() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    // Beklenmeyen hata sayfasına, isteği ayırt etmeye yarayan numarayı gönderir.
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Oturum açan kişinin rolüne göre ekranda kullanılacak kısa etiketi seçer.
    private string GetRoleLabel()
    {
        if (User.IsInRole(KullaniciRolleri.Admin))
        {
            return "Yönetici";
        }

        if (User.IsInRole(KullaniciRolleri.Veteriner))
        {
            return "Veteriner";
        }

        return User.IsInRole(KullaniciRolleri.Uye) ? "Klinik Üyesi" : "Kullanıcı";
    }

    // Ana sayfada role uygun açıklama metnini döndürür.
    private string GetRoleDescription()
    {
        if (User.IsInRole(KullaniciRolleri.Admin))
        {
            return "Yönetici hesabınızla kliniğimizin hizmet ve iletişim bilgilerini görüntüleyebilirsiniz.";
        }

        if (User.IsInRole(KullaniciRolleri.Veteriner))
        {
            return "Veteriner hesabınızla hasta sağlığı ve randevu süreçlerinin bir parçasısınız.";
        }

        return "Evcil dostlarınızın sağlık yolculuğunu kolayca takip edebilmeniz için buradayız.";
    }
}
