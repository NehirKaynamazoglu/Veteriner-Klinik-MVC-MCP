namespace VeterinerKlinik.Web.Models.ApiDtos;

/// <summary>Veterinarian information returned by the API.</summary>
public sealed record VeterinerApiDto(
    int Id,
    string AdSoyad,
    string UzmanlikAlani,
    int KlinikId,
    string KlinikAdi,
    bool AktifMi,
    IReadOnlyList<string> Hizmetler);

/// <summary>A time range during which a veterinarian can accept the requested service.</summary>
public sealed record BosSaatAraligiApiDto(TimeOnly Baslangic, TimeOnly Bitis);

/// <summary>A veterinarian and the open time ranges available for the requested date.</summary>
public sealed record VeterinerUygunlukApiDto(
    int VeterinerId,
    string VeterinerAdi,
    IReadOnlyList<BosSaatAraligiApiDto> BosSaatAraliklari);
