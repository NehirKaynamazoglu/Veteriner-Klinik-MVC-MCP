using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

// Bir hayvana yapılan aşıyı, sonraki doz tarihini ve uygulayan veterineri tutar.
public class AsiKaydi
{
    [Key]
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [Required]
    [MaxLength(150)]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly UygulamaTarihi { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    [MaxLength(2000)]
    public string? Not { get; set; }
}
