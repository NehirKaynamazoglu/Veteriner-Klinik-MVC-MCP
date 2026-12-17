using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IVeterinerHizmetTalepServisi
{
    // Veterinerin henüz sunmadığı, talep edilebilir hizmetleri listeler.
    Task<IReadOnlyList<Hizmet>> TalepEdilebilirHizmetleriListeleAsync(string kullaniciId);
    // Hesap id'sine ait veterinerin daha önce gönderdiği talepleri listeler.
    Task<IReadOnlyList<VeterinerHizmetTalebi>> VeterinerTalepleriniListeleAsync(string kullaniciId);
    // Yönetim ekranı için bekleyen talepleri listeler.
    Task<IReadOnlyList<VeterinerHizmetTalebi>> BekleyenTalepleriListeleAsync();
    // Kullanıcının seçtiği hizmet için talep açar; mümkün değilse false verir.
    Task<bool> TalepOlusturAsync(string kullaniciId, int hizmetId);
    // Talep id'si ve onay kararına göre talebi günceller.
    Task<bool> TalepKarariniVerAsync(int talepId, bool onayla);
}
