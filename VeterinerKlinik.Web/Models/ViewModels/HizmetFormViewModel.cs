using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Hizmet ekleme/düzenleme formunun kullanıcıdan aldığı alanları taşır.
public class HizmetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Hizmet adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(1, 1440, ErrorMessage = "Süre 1 ile 1440 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; } = 30;

    [Range(typeof(decimal), "0", "99999999", ErrorMessage = "Ücret sıfır veya daha yüksek olmalıdır.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;
}
