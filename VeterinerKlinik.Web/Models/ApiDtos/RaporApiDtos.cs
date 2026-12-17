namespace VeterinerKlinik.Web.Models.ApiDtos;

/// <summary>Hizmete göre randevu adetlerini ve tamamlanan randevulardan gelen ücreti taşır.</summary>
public sealed record HizmetCiroApiDto(
    int HizmetId,
    string HizmetAdi,
    int ToplamRandevuSayisi,
    int TamamlananRandevuSayisi,
    decimal Ciro);
