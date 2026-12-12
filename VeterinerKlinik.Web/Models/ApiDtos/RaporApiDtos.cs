namespace VeterinerKlinik.Web.Models.ApiDtos;

/// <summary>Appointment counts and completed revenue grouped by service.</summary>
public sealed record HizmetCiroApiDto(
    int HizmetId,
    string HizmetAdi,
    int ToplamRandevuSayisi,
    int TamamlananRandevuSayisi,
    decimal Ciro);
