using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Aşı formundan gelen alanları ve seçim listelerini taşır; veritabanı kaydı yerine form için kullanılır.
public class AsiKaydiFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Uygulama tarihi")]
    public DateOnly UygulamaTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [StringLength(2000)]
    [Display(Name = "Not")]
    public string? Not { get; set; }

    public List<SelectListItem> EvcilHayvanlar { get; set; } = [];

    public List<SelectListItem> Veterinerler { get; set; } = [];
}
