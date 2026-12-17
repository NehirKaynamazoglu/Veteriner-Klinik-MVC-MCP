using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.ApiDtos;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = KullaniciRolleri.Admin + "," + KullaniciRolleri.Veteriner + "," + KullaniciRolleri.Uye)]
[Route("api/[controller]")]
public sealed class VeterinerlerController(IApiSorguServisi apiSorguServisi) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VeterinerApiDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    // Sorgu adresindeki uzmanlık, hizmet ve aktiflik filtreleriyle veterinerleri JSON olarak listeler.
    public async Task<ActionResult<IReadOnlyList<VeterinerApiDto>>> Get(
        [FromQuery] string? uzmanlik,
        [FromQuery] int? hizmetId,
        [FromQuery] bool? aktifMi,
        CancellationToken cancellationToken)
    {
        if (hizmetId is <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Geçersiz hizmet filtresi",
                Detail = "hizmetId sıfırdan büyük olmalıdır."
            });
        }

        return Ok(await apiSorguServisi.VeterinerleriGetirAsync(
            uzmanlik, hizmetId, aktifMi, cancellationToken));
    }
}
