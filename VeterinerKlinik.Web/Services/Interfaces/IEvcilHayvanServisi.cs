using Microsoft.AspNetCore.Http;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IEvcilHayvanServisi
{
    // Kullanıcı id'si ve rolüne göre erişilebilir hayvanları listeler.
    Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(string? kullaniciId, string rol);
    // Arama ve sayfa parametreleriyle sınırlı hayvan listesini döndürür.
    Task<SayfaliListe<EvcilHayvan>> HayvanlariSayfalaAsync(
        string? kullaniciId, string rol, string? arama, int sayfa, CancellationToken cancellationToken = default);
    // Id ile erişilebilir hayvanı bulur, bulunamazsa null verir.
    Task<EvcilHayvan?> HayvanGetirAsync(int id, string? kullaniciId, string rol);
    // Hayvanı ve isteğe bağlı fotoğrafı kaydeder; işlem yapılamazsa false verir.
    Task<bool> HayvanKaydetAsync(
        EvcilHayvan hayvan, IFormFile? foto, string? kullaniciId, string rol);
    // Yetki kapsamındaki hayvanı siler; bağlı kayıt varsa hata verir.
    Task SilAsync(int id, string? kullaniciId, string rol);
    // Erişilebilir aşıları hayvan, arama ve sayfa filtreleriyle listeler.
    Task<SayfaliListe<AsiKaydi>> AsilariSayfalaAsync(
        string? kullaniciId,
        string rol,
        int? evcilHayvanId,
        string? arama,
        int sayfa,
        CancellationToken cancellationToken = default);
    // Id ile erişilebilir aşı kaydını getirir.
    Task<AsiKaydi?> AsiGetirAsync(int id, string? kullaniciId, string rol);
    // Aşı kaydını doğrular ve ekler/günceller; uygun değilse false döndürür.
    Task<bool> AsiKaydetAsync(AsiKaydi asi, string? kullaniciId, string rol);
    // Erişilebilir aşıyı siler, kayıt yoksa false verir.
    Task<bool> AsiSilAsync(int id, string? kullaniciId, string rol);
    // Hayvan sahibi seçim listesi için üye hesaplarını verir.
    Task<IReadOnlyList<UygulamaKullanicisi>> UyeHesaplariniListeleAsync();
    // Aşı formunda seçilebilecek aktif veterinerleri listeler.
    Task<IReadOnlyList<Veteriner>> AsiVeterinerleriniListeleAsync(string? kullaniciId, string rol);
}
