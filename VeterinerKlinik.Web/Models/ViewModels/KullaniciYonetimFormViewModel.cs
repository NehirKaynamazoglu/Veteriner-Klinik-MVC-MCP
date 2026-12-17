using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class KullaniciYonetimFormViewModel : IValidatableObject
{
    // Id boşsa form yeni hesap içindir; doluysa var olan hesap güncellenir.
    public string? Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Soyad")]
    public string Soyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(256)]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Rol seçiniz.")]
    [Display(Name = "Rol")]
    public string Rol { get; set; } = KullaniciRolleri.Uye;

    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [StringLength(150)]
    [Display(Name = "Uzmanlık alanı")]
    public string? UzmanlikAlani { get; set; }

    [StringLength(100)]
    [Display(Name = "Geçici parola")]
    public string? GeciciParola { get; set; }

    public List<SelectListItem> Roller { get; set; } = [];

    public List<SelectListItem> Klinikler { get; set; } = [];

    // Rol seçimine bağlı ek zorunlulukları kontrol eder; hataları ilgili form alanına bağlar.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Id) && string.IsNullOrWhiteSpace(GeciciParola))
        {
            yield return new ValidationResult("Yeni kullanıcı için geçici parola zorunludur.", [nameof(GeciciParola)]);
        }

        if (Rol == KullaniciRolleri.Veteriner && !KlinikId.HasValue)
        {
            yield return new ValidationResult("Veteriner rolü için klinik seçiniz.", [nameof(KlinikId)]);
        }

        if (Rol == KullaniciRolleri.Veteriner && string.IsNullOrWhiteSpace(UzmanlikAlani))
        {
            yield return new ValidationResult("Veteriner rolü için uzmanlık alanı giriniz.", [nameof(UzmanlikAlani)]);
        }
    }
}
