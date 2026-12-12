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
    public async Task<ActionResult<EvcilHayvanAsiApiDto>> Asilar(
        int id, CancellationToken cancellationToken)
    {
        var ownerId = await apiSorguServisi.HayvanSahibiniGetirAsync(id, cancellationToken);
        if (ownerId is null)
        {
            return NotFound();
        }

        if (User.IsInRole(KullaniciRolleri.Uye)
            && !string.Equals(ownerId, User.FindFirstValue(ClaimTypes.NameIdentifier), StringComparison.Ordinal))
        {
            return Forbid();
        }

        var vaccinations = await apiSorguServisi.AsiGecmisiniGetirAsync(id, cancellationToken);
        return vaccinations is null ? NotFound() : Ok(vaccinations);
    }
}
