namespace VeterinerKlinik.Web.Models.ApiDtos;

/// <summary>Hayvanın aşı adı, tarihleri ve uygulayan veteriner bilgisini API yanıtında taşır.</summary>
public sealed record AsiKaydiApiDto(
    int Id,
    string AsiAdi,
    DateOnly UygulamaTarihi,
    DateOnly? SonrakiDozTarihi,
    string VeterinerAdi,
    string? Not);

/// <summary>Hayvanın aşı geçmişiyle yaklaşan ve geciken dozları API yanıtında bir arada taşır.</summary>
public sealed record EvcilHayvanAsiApiDto(
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    IReadOnlyList<AsiKaydiApiDto> AsiGecmisi,
    IReadOnlyList<AsiKaydiApiDto> YaklasanAsilar,
    IReadOnlyList<AsiKaydiApiDto> GecikenAsilar);
