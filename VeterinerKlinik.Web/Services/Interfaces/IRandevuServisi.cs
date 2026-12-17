using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRandevuServisi
{
    // Süresi geçmiş onaylı randevuları tamamlandı durumuna getirir.
    Task GecmisOnayliRandevulariTamamlaAsync(CancellationToken cancellationToken = default);
    // Yetkili kullanıcının arama ve sayfa ölçütlerine uyan randevularını listeler.
    Task<SayfaliListe<Randevu>> SayfaliListeleAsync(
        string kullaniciId, string rol, string? arama, int sayfa, CancellationToken cancellationToken = default);
    // Id ile yetkili kullanıcının görebileceği randevuyu bulur.
    Task<Randevu?> GetirAsync(
        int id, string kullaniciId, string rol, CancellationToken cancellationToken = default);
    // Web formu verileriyle randevu oluşturur; başarı durumunu true/false olarak verir.
    Task<bool> OlusturAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        string rol,
        CancellationToken cancellationToken = default);
    // API'den gelen değerlerle randevu oluşturur; oluşan kaydı veya başarısızsa null döndürür.
    Task<Randevu?> OlusturApiAsync(
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateTime baslangicYerel,
        string? sikayet,
        string kullaniciId,
        string rol,
        string? uyeId,
        CancellationToken cancellationToken = default);
    // Randevu durumunu yetki ve geçiş kurallarını kontrol ederek değiştirir, sonucu mesajla döndürür.
    Task<RandevuDurumGuncellemeSonucu> DurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        string rol,
        string? muayeneNotu = null);
    // Tamamlanmış randevunun muayene notunu erişim kontrolüyle günceller.
    Task<bool> MuayeneNotuGuncelleAsync(
        int randevuId,
        string? muayeneNotu,
        string kullaniciId,
        string rol);
    // Id ile randevuyu siler.
    Task SilAsync(int id);
}

// Durum güncelleme işleminin başarılı olup olmadığını ve kullanıcıya gösterilecek mesajı taşır.
public sealed record RandevuDurumGuncellemeSonucu(bool Basarili, string Mesaj);
