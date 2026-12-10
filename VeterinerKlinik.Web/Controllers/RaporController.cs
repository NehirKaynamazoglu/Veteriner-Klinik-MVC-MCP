using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner)]
public class RaporController(IRaporServisi raporServisi) : Controller
{
    public async Task<IActionResult> Index() => View(await raporServisi.RaporuGetirAsync());
}
