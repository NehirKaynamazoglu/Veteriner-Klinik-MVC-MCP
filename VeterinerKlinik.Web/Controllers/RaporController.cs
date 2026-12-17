using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner)]
public class RaporController(IRaporServisi raporServisi) : Controller
{
    // Oturumdaki kullanıcıyı ve rolünü kontrol ederek rapor verisini alıp sayfaya gönderir.
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Forbid();
        }

        var role = User.IsInRole(KullaniciRolleri.Admin)
            ? KullaniciRolleri.Admin
            : KullaniciRolleri.Veteriner;
        return View(await raporServisi.RaporuGetirAsync(userId, role, cancellationToken));
    }
}
