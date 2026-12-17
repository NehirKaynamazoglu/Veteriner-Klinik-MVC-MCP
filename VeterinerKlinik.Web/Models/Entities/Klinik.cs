using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

// Kliniğin iletişim ve çalışma saati bilgilerini tutar.
public class Klinik
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Ad { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Adres { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Telefon { get; set; } = string.Empty;

    public TimeOnly AcilisSaati { get; set; }

    public TimeOnly KapanisSaati { get; set; }

    public bool AktifMi { get; set; } = true;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
