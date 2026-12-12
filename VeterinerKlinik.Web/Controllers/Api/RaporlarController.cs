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
    public async Task<ActionResult<IReadOnlyList<HizmetCiroApiDto>>> HizmetCiro(
        CancellationToken cancellationToken) =>
        Ok(await apiSorguServisi.HizmetCiroRaporuGetirAsync(cancellationToken));
}
