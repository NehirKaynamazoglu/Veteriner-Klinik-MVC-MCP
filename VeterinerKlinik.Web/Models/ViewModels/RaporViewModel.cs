using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Rapor ekranında gösterilen toplamları, özetleri ve aşı uyarılarını bir arada taşır.
public sealed class RaporViewModel
{
    public int ToplamHayvan { get; init; }

    public int ToplamRandevu { get; init; }

    public decimal ToplamCiro { get; init; }

    public IReadOnlyList<RandevuDurumRaporu> RandevuDurumlari { get; init; } = [];

    public IReadOnlyList<HizmetRaporu> HizmetOzetleri { get; init; } = [];

    public IReadOnlyList<VeterinerRaporu> VeterinerOzetleri { get; init; } = [];

    public IReadOnlyList<AsiKaydi> AsiUyarilari { get; init; } = [];
}

// Grafik/özet alanında randevu durumuna göre toplam adedi tutar.
public sealed record RandevuDurumRaporu(RandevuDurumu Durum, int Adet);

// Bir hizmetin randevu adedini ve tamamlananlardan elde edilen geliri tutar.
public sealed record HizmetRaporu(string HizmetAdi, int RandevuSayisi, decimal Ciro);

// Veteriner başına randevu sayısını tutar.
public sealed record VeterinerRaporu(string VeterinerAdi, int RandevuSayisi);
