using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Veterinerin gün/saat müsaitlik formu ile mevcut kayıt ve gün seçeneklerini taşır.
public class VeterinerMusaitlikFormViewModel
{
    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç saati")]
    public TimeOnly BaslangicSaati { get; set; } = new(9, 0);

    [Display(Name = "Bitiş saati")]
    public TimeOnly BitisSaati { get; set; } = new(18, 0);

    [Display(Name = "Nöbetçi")]
    public bool NobetciMi { get; set; }

    public int VeterinerId { get; set; }

    public List<VeterinerMusaitlik> Kayitlar { get; set; } = [];

    public List<SelectListItem> GunSecenekleri { get; set; } = [];

    public string VeterinerAdi { get; set; } = string.Empty;
}
