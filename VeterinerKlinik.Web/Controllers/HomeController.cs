using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

public class HomeController(AppDbContext dbContext) : Controller
{
    public async Task<IActionResult> Index()
    {
        var clinic = await dbContext.Klinikler
            .AsNoTracking()
            .Where(item => item.AktifMi)
            .OrderBy(item => item.Id)
            .FirstOrDefaultAsync();

        var services = await dbContext.Hizmetler
            .AsNoTracking()
            .Where(item => item.AktifMi)
            .OrderBy(item => item.Ad)
            .Select(item => new
            {
                Ad = item.Ad,
                item.Aciklama,
                SureDakika = item.SureDakika,
                item.Ucret
            })
            .ToListAsync();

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

    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult SayfaBulunamadi() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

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
