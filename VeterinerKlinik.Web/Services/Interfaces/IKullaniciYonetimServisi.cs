namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKullaniciYonetimServisi
{
    Task<IReadOnlyList<KullaniciYonetimKaydi>> ListeleAsync();
    Task<KullaniciYonetimKaydi?> GetirAsync(string id);
    Task KaydetAsync(
        string id,
        string ad,
        string soyad,
        string eposta,
        string? telefon,
        string rol,
        int? klinikId,
        string? uzmanlikAlani);
}
