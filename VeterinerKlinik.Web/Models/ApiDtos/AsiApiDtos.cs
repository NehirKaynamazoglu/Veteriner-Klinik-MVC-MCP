namespace VeterinerKlinik.Web.Models.ApiDtos;

/// <summary>A vaccination record for a pet.</summary>
public sealed record AsiKaydiApiDto(
    int Id,
    string AsiAdi,
    DateOnly UygulamaTarihi,
    DateOnly? SonrakiDozTarihi,
    string VeterinerAdi,
    string? Not);

/// <summary>Vaccination history and upcoming or overdue doses for a pet.</summary>
public sealed record EvcilHayvanAsiApiDto(
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    IReadOnlyList<AsiKaydiApiDto> AsiGecmisi,
    IReadOnlyList<AsiKaydiApiDto> YaklasanAsilar,
    IReadOnlyList<AsiKaydiApiDto> GecikenAsilar);
