using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinik.Web.Models.Entities;

// Klinikte sunulan hizmetin adı, süresi, ücreti ve aktiflik bilgisini tutar.
public class Hizmet
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Ad { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Aciklama { get; set; }

    [Range(1, 1440)]
    public int SureDakika { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Ucret { get; set; }

    public bool AktifMi { get; set; } = true;

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
