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
public sealed class RandevularController(
    IApiSorguServisi apiSorguServisi,
    IRandevuServisi randevuServisi) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RandevuApiDto>>(StatusCodes.Status200OK)]
    // GET /api/randevular isteğinde oturum sahibinin erişebildiği randevuları JSON listesi olarak verir.
    public async Task<ActionResult<IReadOnlyList<RandevuApiDto>>> Get(CancellationToken cancellationToken)
    {
        var userId = KullaniciId;
        if (userId is null)
        {
            return Unauthorized();
        }

        return Ok(await apiSorguServisi.RandevulariGetirAsync(userId, AktifRol, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<RandevuApiDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    // URL'deki id'ye ait randevuyu bulur; varsa JSON, yoksa 404 yanıtı verir.
    public async Task<ActionResult<RandevuApiDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var userId = KullaniciId;
        if (userId is null)
        {
            return Unauthorized();
        }

        var appointment = await apiSorguServisi.RandevuGetirAsync(id, userId, AktifRol, cancellationToken);
        return appointment is null ? NotFound() : Ok(appointment);
    }

    [HttpGet("uygunluk")]
    [ProducesResponseType<IReadOnlyList<VeterinerUygunlukApiDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    // Sorgu adresindeki hizmet id'si ve tarih ile o günün uygun saatlerini JSON olarak döndürür.
    public async Task<ActionResult<IReadOnlyList<VeterinerUygunlukApiDto>>> Uygunluk(
        [FromQuery] int? hizmetId,
        [FromQuery] DateOnly? tarih,
        CancellationToken cancellationToken)
    {
        if (hizmetId is null or <= 0
            || !tarih.HasValue
            || tarih.Value < DateOnly.FromDateTime(DateTime.Today))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Geçersiz uygunluk sorgusu",
                Detail = "hizmetId pozitif olmalı ve tarih bugüne eşit veya ileri bir tarih olmalıdır."
            });
        }

        var availability = await apiSorguServisi.UygunluguGetirAsync(
            hizmetId.Value, tarih.Value, cancellationToken);
        return availability is null
            ? BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Geçersiz hizmet",
                Detail = "Belirtilen aktif hizmet bulunamadı."
            })
            : Ok(availability);
    }

    [HttpPost]
    [ProducesResponseType<RandevuApiDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    // POST gövdesindeki istek nesnesini randevuya çevirir; sahiplik ve uygunluk kontrollerinden sonra 201 yanıtı verir.
    public async Task<ActionResult<RandevuApiDto>> Post(
        RandevuOlusturApiIstegi request,
        CancellationToken cancellationToken)
    {
        var userId = KullaniciId;
        if (userId is null)
        {
            return Unauthorized();
        }

        // Admin/veteriner başka bir üye adına işlem yapabilir; üye ise kendi hesabını kullanır.
        string uyeId;
        if (AktifRol is KullaniciRolleri.Admin or KullaniciRolleri.Veteriner)
        {
            if (string.IsNullOrWhiteSpace(request.UyeId))
            {
                return BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Üye seçilmedi",
                    Detail = "Admin ve veterinerler randevu için UyeId belirtmelidir."
                });
            }

            uyeId = request.UyeId;
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.UyeId)
                && !string.Equals(request.UyeId, userId, StringComparison.Ordinal))
            {
                return Forbid();
            }

            uyeId = userId;
        }

        var petOwnerId = await apiSorguServisi.HayvanSahibiniGetirAsync(
            request.EvcilHayvanId, userId, AktifRol, cancellationToken);
        if (petOwnerId is null)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Geçersiz evcil hayvan",
                Detail = "Belirtilen evcil hayvan bulunamadı."
            });
        }

        if (!string.Equals(petOwnerId, uyeId, StringComparison.Ordinal))
        {
            return AktifRol is KullaniciRolleri.Admin or KullaniciRolleri.Veteriner
                ? BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Geçersiz sahiplik",
                    Detail = "Seçilen evcil hayvan belirtilen UyeId hesabına ait değil."
                })
                : Forbid();
        }

        // API'den gelen saat bilgisini klinik uygulamasının yerel saat biçimine çeviriyoruz.
        var localStart = TimeZoneInfo.ConvertTime(request.BaslangicZamani, TimeZoneInfo.Local).DateTime;
        var appointment = await randevuServisi.OlusturApiAsync(
            request.EvcilHayvanId,
            request.VeterinerId,
            request.HizmetId,
            DateTime.SpecifyKind(localStart, DateTimeKind.Unspecified),
            request.Sikayet,
            userId,
            AktifRol,
            uyeId,
            cancellationToken);
        if (appointment is null)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Randevu oluşturulamadı",
                Detail = "Hekim, hizmet ve saat uygunluğunu kontrol edin; randevu kurallarından biri sağlanmadı."
            });
        }

        var response = await apiSorguServisi.RandevuGetirAsync(
            appointment.Id, userId, AktifRol, cancellationToken);
        if (response is null)
        {
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Randevu kaydı oluşturuldu ancak yanıt yüklenemedi.");
        }

        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, response);
    }

    // API çağrısını yapan hesabın kimliği ve rolü erişim denetiminde kullanılır.
    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private string AktifRol =>
        User.IsInRole(KullaniciRolleri.Admin) ? KullaniciRolleri.Admin
        : User.IsInRole(KullaniciRolleri.Veteriner) ? KullaniciRolleri.Veteriner
        : KullaniciRolleri.Uye;
}
