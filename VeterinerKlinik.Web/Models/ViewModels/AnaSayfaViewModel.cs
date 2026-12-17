namespace VeterinerKlinik.Web.Models.ViewModels;

// Ana sayfanın klinik, hizmet ve oturum açmış kullanıcıya ait gösterim bilgilerini taşır.
public sealed class AnaSayfaViewModel
{
    public KlinikOzetViewModel Klinik { get; init; } = new();

    public IReadOnlyList<HizmetOzetViewModel> Hizmetler { get; init; } = Array.Empty<HizmetOzetViewModel>();

    public bool KullaniciOturumAcik { get; init; }

    public string KullaniciAdi { get; init; } = string.Empty;

    public string KullaniciRolEtiketi { get; init; } = "Klinik Üyesi";

    public string KullaniciRolBilgilendirmesi { get; init; } =
        "Evcil dostlarınızın sağlık yolculuğunu kolayca takip edebilmeniz için buradayız.";
}

// Ana sayfada gösterilecek klinik iletişim ve çalışma saatlerini tutar.
public sealed class KlinikOzetViewModel
{
    public string Ad { get; init; } = "Veteriner Klinik Merkezi";

    public string Adres { get; init; } = "Adres bilgisi için lütfen kliniğimizle iletişime geçin.";

    public string Telefon { get; init; } = "Telefon bilgisi için lütfen kliniğimizle iletişime geçin.";

    public string TelefonBaglantisi { get; init; } = string.Empty;

    public string AcilisSaati { get; init; } = "09:00";

    public string KapanisSaati { get; init; } = "18:00";
}

// Hizmet kartında gösterilecek kısa hizmet bilgisini tutar.
public sealed class HizmetOzetViewModel
{
    public string Ad { get; init; } = string.Empty;

    public string Aciklama { get; init; } = "Detaylı bilgi için kliniğimizle iletişime geçin.";

    public int SureDakika { get; init; }

    public string UcretGosterimi { get; init; } = string.Empty;
}
