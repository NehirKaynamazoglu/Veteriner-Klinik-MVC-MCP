namespace VeterinerKlinik.Web.Services;

// Hesap ve veteriner profilinden yönetici listesinde ihtiyaç duyulan alanları bir arada tutar.
public sealed record KullaniciYonetimKaydi(
    string Id,
    string Ad,
    string Soyad,
    string Eposta,
    string? Telefon,
    string Rol,
    int? KlinikId,
    string? UzmanlikAlani);
