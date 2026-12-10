using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.ViewModels;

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

public sealed record RandevuDurumRaporu(RandevuDurumu Durum, int Adet);

public sealed record HizmetRaporu(string HizmetAdi, int RandevuSayisi, decimal Ciro);

public sealed record VeterinerRaporu(string VeterinerAdi, int RandevuSayisi);
