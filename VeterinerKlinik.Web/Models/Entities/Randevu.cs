using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.Entities;

// Bir hayvan, veteriner ve hizmet arasındaki randevu bilgisini veritabanında temsil eder.
public class Randevu
{
    [Key]
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }

    public Hizmet Hizmet { get; set; } = null!;

    public DateTime BaslangicZamani { get; set; }

    public DateTime BitisZamani { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Beklemede;

    [MaxLength(1000)]
    public string? Sikayet { get; set; }

    [MaxLength(2000)]
    public string? VeterinerNotu { get; set; }

    [MaxLength(2000)]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}
