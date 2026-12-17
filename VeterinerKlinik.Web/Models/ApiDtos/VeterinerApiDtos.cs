namespace VeterinerKlinik.Web.Models.ApiDtos;

/// <summary>Veterinerin temel profilini ve sunduğu hizmetleri API yanıtında taşır.</summary>
public sealed record VeterinerApiDto(
    int Id,
    string AdSoyad,
    string UzmanlikAlani,
    int KlinikId,
    string KlinikAdi,
    bool AktifMi,
    IReadOnlyList<string> Hizmetler);

/// <summary>Veterinerin hizmet verebildiği boş saat aralığının başlangıç ve bitişini tutar.</summary>
public sealed record BosSaatAraligiApiDto(TimeOnly Baslangic, TimeOnly Bitis);

/// <summary>İstenen tarih için veteriner bilgisini ve uygun saat aralıklarını bir arada taşır.</summary>
public sealed record VeterinerUygunlukApiDto(
    int VeterinerId,
    string VeterinerAdi,
    IReadOnlyList<BosSaatAraligiApiDto> BosSaatAraliklari);
