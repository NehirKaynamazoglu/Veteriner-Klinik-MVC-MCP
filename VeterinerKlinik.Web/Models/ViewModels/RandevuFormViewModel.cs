using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Randevu formundan gelen alanları ve ekranda seçilecek açılır liste seçeneklerini taşır.
public class RandevuFormViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Randevu saati seçiniz.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Başlangıç zamanı")]
    public DateTime BaslangicZamani { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(9);

    [StringLength(1000)]
    [Display(Name = "Şikayet / açıklama")]
    public string? Sikayet { get; set; }

    public List<SelectListItem> EvcilHayvanlar { get; set; } = [];

    public List<SelectListItem> Veterinerler { get; set; } = [];

    public List<SelectListItem> Hizmetler { get; set; } = [];
}

