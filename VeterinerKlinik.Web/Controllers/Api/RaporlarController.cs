using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.ApiDtos;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner)]
[Route("api/[controller]")]
public sealed class RaporlarController(IApiSorguServisi apiSorguServisi) : ControllerBase
{
    [HttpGet("hizmet-ciro")]
    [ProducesResponseType<IReadOnlyList<HizmetCiroApiDto>>(StatusCodes.Status200OK)]
    // Yönetici veya veteriner için kullanıcının rolüne göre hizmet gelir raporunu JSON döndürür.
    public async Task<ActionResult<IReadOnlyList<HizmetCiroApiDto>>> HizmetCiro(
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var role = User.IsInRole(KullaniciRolleri.Admin)
            ? KullaniciRolleri.Admin
            : KullaniciRolleri.Veteriner;
        return Ok(await apiSorguServisi.HizmetCiroRaporuGetirAsync(userId, role, cancellationToken));
    }
}
