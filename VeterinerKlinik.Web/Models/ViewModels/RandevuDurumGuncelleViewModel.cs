using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.ViewModels;

public sealed class RandevuDurumGuncelleViewModel
{
    [Required]
    public int Id { get; set; }

    [Required]
    public RandevuDurumu YeniDurum { get; set; }

    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string? MuayeneNotu { get; set; }
}
