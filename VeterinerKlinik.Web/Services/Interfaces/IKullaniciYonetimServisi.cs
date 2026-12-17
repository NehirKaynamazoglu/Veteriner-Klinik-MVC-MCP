using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKullaniciYonetimServisi
{
    // Arama metni ve sayfaya göre yönetim listesi kayıtlarını döndürür.
    Task<SayfaliListe<KullaniciYonetimKaydi>> SayfaliListeleAsync(
        string? arama, int sayfa, CancellationToken cancellationToken = default);
    // Id ile hesabı ve yönetimde gösterilecek özetini bulur.
    Task<KullaniciYonetimKaydi?> GetirAsync(string id);
    // Verilen kişisel bilgiler, rol ve gerekiyorsa veteriner bilgileriyle hesap açar.
    Task OlusturAsync(
        string ad,
        string soyad,
        string eposta,
        string? telefon,
        string rol,
        string geciciParola,
        int? klinikId,
        string? uzmanlikAlani);
    // Id ile bulunan hesabın bilgilerini ve rolünü günceller.
    Task KaydetAsync(
        string id,
        string ad,
        string soyad,
        string eposta,
        string? telefon,
        string rol,
        int? klinikId,
        string? uzmanlikAlani);
    // Kullanıcı id'sini, aktif yöneticinin id'siyle karşılaştırıp hesabı siler.
    Task SilAsync(string id, string aktifKullaniciId);
}
