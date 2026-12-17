using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Hayvan formunun girdilerini ve seçim seçeneklerini taşır; doğrudan entity'yi forma açmayız.
public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    // Kaydın hangi üye hesabına ait olduğunu belirtir; üye rolünde sunucu oturumdan belirler.
    [Required]
    [Display(Name = "Sahip")]
    public string SahipId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hayvan adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Range(typeof(decimal), "0.01", "999.99", ErrorMessage = "Kilo 0,01 ile 999,99 arasında olmalıdır.", ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    [StringLength(30)]
    [Display(Name = "Cinsiyet")]
    public string? Cinsiyet { get; set; }

    [StringLength(2000)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }

    // Yükleme alanından gelen yeni fotoğraf; MevcutFotoYolu kayıtlı görseli tekrar göstermek içindir.
    [FotoDosyasi]
    [Display(Name = "Fotoğraf (.jpg, .jpeg, .png veya .webp, en fazla 5 MB)")]
    public IFormFile? Foto { get; set; }

    public string? MevcutFotoYolu { get; set; }

    public List<SelectListItem> Sahipler { get; set; } = [];
}
