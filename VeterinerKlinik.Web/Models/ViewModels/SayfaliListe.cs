namespace VeterinerKlinik.Web.Models.ViewModels;

public interface ISayfaliListe
{
    int Sayfa { get; }
    int SayfaBoyutu { get; }
    int ToplamKayit { get; }
    int ToplamSayfa { get; }
    string? Arama { get; }
}

public sealed record SayfaliListe<T>(
    IReadOnlyList<T> Kayitlar,
    int Sayfa,
    int SayfaBoyutu,
    int ToplamKayit,
    string? Arama) : ISayfaliListe
{
    public int ToplamSayfa => Math.Max(1, (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu));
}
