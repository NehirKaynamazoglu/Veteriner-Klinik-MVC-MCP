namespace VeterinerKlinik.Web.Models.ViewModels;

// Sayfalı listelerin ortak sayfa, kayıt ve arama bilgilerini okumak için kullanılan sözleşme.
public interface ISayfaliListe
{
    int Sayfa { get; }
    int SayfaBoyutu { get; }
    int ToplamKayit { get; }
    int ToplamSayfa { get; }
    string? Arama { get; }
}

// Bir sayfadaki kayıtları ve liste gezinme bilgilerini tek nesnede tutar.
public sealed record SayfaliListe<T>(
    IReadOnlyList<T> Kayitlar,
    int Sayfa,
    int SayfaBoyutu,
    int ToplamKayit,
    string? Arama) : ISayfaliListe
{
    // Kayıt sayısı sıfır olsa bile görünümün en az bir sayfa gösterebilmesini sağlar.
    public int ToplamSayfa => Math.Max(1, (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu));
}
