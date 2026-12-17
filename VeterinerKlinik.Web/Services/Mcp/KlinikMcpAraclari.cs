using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol.Server;
using VeterinerKlinik.Web.Models.ApiDtos;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Mcp;

[McpServerToolType]
public static class KlinikMcpAraclari
{
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Aktif hizmet için belirtilen tarihte uygun veteriner ve boş saat aralıklarını getirir.")]
    // MCP aracına verilen hizmet ve tarih için uygun saatleri sorgular; sonuç bulunamazsa açıklayıcı hata verir.
    public static async Task<IReadOnlyList<VeterinerUygunlukApiDto>> UygunSaatler(
        [Description("Aktif hizmetin kimliği")] int hizmetId,
        [Description("Tarih, YYYY-MM-DD biçiminde")] DateOnly tarih,
        IApiSorguServisi apiSorguServisi,
        CancellationToken cancellationToken)
    {
        var result = await apiSorguServisi.UygunluguGetirAsync(hizmetId, tarih, cancellationToken);
        return result ?? throw new InvalidOperationException("Aktif hizmet bulunamadı.");
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının yetkili olduğu hayvanın aşı geçmişi, yaklaşan ve geciken dozlarını getirir.")]
    // Giriş yapan kişinin kimliğini kullanarak erişebildiği hayvanın aşı takvimini getirir.
    public static async Task<EvcilHayvanAsiApiDto> AsiTakvimi(
        [Description("Evcil hayvanın kimliği")] int evcilHayvanId,
        ClaimsPrincipal user,
        IApiSorguServisi apiSorguServisi,
        CancellationToken cancellationToken)
    {
        var (userId, role) = KimligiCoz(user);
        var result = await apiSorguServisi.AsiGecmisiniGetirAsync(
            evcilHayvanId, userId, role, cancellationToken);
        return result ?? throw new InvalidOperationException("Hayvan bulunamadı veya bu kayda erişim yetkisi yok.");
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcı kapsamı, hizmet süresi, çalışma saatleri ve çakışma kurallarını doğrulayarak randevu isteği oluşturur.")]
    // MCP isteğindeki hayvan, veteriner, hizmet ve saati doğrular; uygunsa randevu oluşturup yanıtını döndürür.
    public static async Task<RandevuApiDto> RandevuOlustur(
        [Description("Evcil hayvanın kimliği")] int evcilHayvanId,
        [Description("Veterinerin kimliği")] int veterinerId,
        [Description("Hizmetin kimliği")] int hizmetId,
        [Description("Başlangıç zamanı, ISO 8601 ve saat dilimi ofsetiyle")] DateTimeOffset baslangicZamani,
        [Description("Admin/veteriner için hayvan sahibinin Identity kimliği; üye kendi kimliğini kullanır")]
        string? uyeId,
        [Description("İsteğe bağlı şikayet veya açıklama")] string? sikayet,
        ClaimsPrincipal user,
        IRandevuServisi randevuServisi,
        IApiSorguServisi apiSorguServisi,
        CancellationToken cancellationToken)
    {
        var (userId, role) = KimligiCoz(user);
        if (role is KullaniciRolleri.Admin or KullaniciRolleri.Veteriner
            && string.IsNullOrWhiteSpace(uyeId))
        {
            throw new InvalidOperationException("Admin ve veterinerler UyeId belirtmelidir.");
        }

        if (role == KullaniciRolleri.Uye
            && !string.IsNullOrWhiteSpace(uyeId)
            && !string.Equals(uyeId, userId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Üye yalnızca kendi hesabı için randevu oluşturabilir.");
        }

        var localStart = TimeZoneInfo.ConvertTime(baslangicZamani, TimeZoneInfo.Local).DateTime;
        var appointment = await randevuServisi.OlusturApiAsync(
            evcilHayvanId,
            veterinerId,
            hizmetId,
            DateTime.SpecifyKind(localStart, DateTimeKind.Unspecified),
            sikayet,
            userId,
            role,
            role == KullaniciRolleri.Uye ? userId : uyeId,
            cancellationToken);
        if (appointment is null)
        {
            throw new InvalidOperationException(
                "Randevu oluşturulamadı; hayvan kapsamını, veteriner-hizmet eşleşmesini ve uygun saati kontrol edin.");
        }

        return await apiSorguServisi.RandevuGetirAsync(
                   appointment.Id, userId, role, cancellationToken)
               ?? throw new InvalidOperationException("Oluşturulan randevu yanıtı yüklenemedi.");
    }

    // Oturum bilgisinden kullanıcı id'sini ve uygulamadaki rolünü çıkarır.
    private static (string KullaniciId, string Rol) KimligiCoz(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            throw new InvalidOperationException("Kimliği doğrulanmış kullanıcı bulunamadı.");
        }

        var role = user.IsInRole(KullaniciRolleri.Admin)
            ? KullaniciRolleri.Admin
            : user.IsInRole(KullaniciRolleri.Veteriner)
                ? KullaniciRolleri.Veteriner
                : user.IsInRole(KullaniciRolleri.Uye)
                    ? KullaniciRolleri.Uye
                    : throw new InvalidOperationException("MCP araçlarını kullanmak için uygulama rolü gereklidir.");
        return (userId, role);
    }
}
