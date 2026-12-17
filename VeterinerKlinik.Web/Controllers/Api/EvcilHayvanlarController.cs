using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.ApiDtos;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner + "," + KullaniciRolleri.Uye)]
[Route("api/[controller]")]
public sealed class EvcilHayvanlarController(IApiSorguServisi apiSorguServisi) : ControllerBase
{
    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType<EvcilHayvanAsiApiDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // URL'deki id hayvanı belirtir; oturum sahibi ve rolüyle erişim denetlenip aşı geçmişi JSON olarak döner.
    public async Task<ActionResult<EvcilHayvanAsiApiDto>> Asilar(
        int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var role = User.IsInRole(KullaniciRolleri.Admin)
            ? KullaniciRolleri.Admin
            : User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciRolleri.Veteriner : KullaniciRolleri.Uye;
        var vaccinations = await apiSorguServisi.AsiGecmisiniGetirAsync(
            id, userId, role, cancellationToken);
        return vaccinations is null ? NotFound() : Ok(vaccinations);
    }
}
