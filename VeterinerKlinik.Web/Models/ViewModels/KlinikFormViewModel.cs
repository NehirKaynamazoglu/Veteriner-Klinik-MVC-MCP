using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Klinik oluşturma ve düzenleme formunun alanlarını taşır.
public class KlinikFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(500)]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Display(Name = "Açılış saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Display(Name = "Kapanış saati")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;
}
