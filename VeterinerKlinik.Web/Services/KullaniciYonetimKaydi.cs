namespace VeterinerKlinik.Web.Services;

public sealed record KullaniciYonetimKaydi(
    string Id,
    string Ad,
    string Soyad,
    string Eposta,
    string? Telefon,
    string Rol,
    int? KlinikId,
    string? UzmanlikAlani);
