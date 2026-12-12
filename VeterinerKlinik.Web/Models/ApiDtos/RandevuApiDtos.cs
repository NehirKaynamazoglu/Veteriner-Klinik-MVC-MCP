using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.ApiDtos;

/// <summary>An appointment returned by the API.</summary>
public sealed record RandevuApiDto(
    int Id,
    int EvcilHayvanId,
    string EvcilHayvanAdi,
    string SahipId,
    int VeterinerId,
    string VeterinerAdi,
    int HizmetId,
    string HizmetAdi,
    DateTimeOffset BaslangicZamani,
    DateTimeOffset BitisZamani,
    decimal Ucret,
    RandevuDurumu Durum,
    string? Sikayet);

/// <summary>Payload for creating an appointment.</summary>
public sealed record RandevuOlusturApiIstegi
{
    [Range(1, int.MaxValue)]
    public int EvcilHayvanId { get; init; }

    [Range(1, int.MaxValue)]
    public int VeterinerId { get; init; }

    [Range(1, int.MaxValue)]
    public int HizmetId { get; init; }

    [Required]
    public DateTimeOffset BaslangicZamani { get; init; }

    [MaxLength(1000)]
    public string? Sikayet { get; init; }

    public string? UyeId { get; init; }
}
