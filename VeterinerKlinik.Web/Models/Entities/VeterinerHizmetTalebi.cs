using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.Entities;

// Veterinerin bir hizmeti sunmak için gönderdiği ve yöneticinin yanıtlayacağı talebi temsil eder.
public class VeterinerHizmetTalebi
{
    [Key]
    public int Id { get; set; }

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }

    public Hizmet Hizmet { get; set; } = null!;

    public VeterinerHizmetTalepDurumu Durum { get; set; } = VeterinerHizmetTalepDurumu.Bekliyor;

    public DateTime OlusturulmaZamani { get; set; } = DateTime.UtcNow;
}
