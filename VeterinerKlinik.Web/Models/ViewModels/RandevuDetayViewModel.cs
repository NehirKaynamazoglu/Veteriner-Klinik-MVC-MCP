using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Randevu detay görünümüne kaydı, kullanıcı rolünü ve durum/not formundaki değerleri taşır.
public class RandevuDetayViewModel
{
    public Randevu Randevu { get; set; } = null!;

    public bool YoneticiMi { get; set; }

    public bool VeterinerMi { get; set; }

    public int Id { get; set; }

    public RandevuDurumu YeniDurum { get; set; }

    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string? MuayeneNotu { get; set; }
}
