using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

// Veterinerin hangi gün ve saatlerde çalışabildiğini, nöbetçi olup olmadığını tutar.
public class VeterinerMusaitlik
{
    [Key]
    public int Id { get; set; }

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public DayOfWeek Gun { get; set; }

    public TimeOnly BaslangicSaati { get; set; }

    public TimeOnly BitisSaati { get; set; }

    public bool NobetciMi { get; set; }

    public bool AktifMi { get; set; } = true;
}
