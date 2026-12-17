using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Veteriner formundaki profil bilgileriyle klinik ve hesap seçimlerini taşır.
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Uzmanlık alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Biyografi")]
    public string? Biyografi { get; set; }

    [Required(ErrorMessage = "Klinik seçiniz.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    [Required(ErrorMessage = "Veteriner hesabı seçiniz.")]
    [Display(Name = "Kullanıcı hesabı")]
    public string UygulamaKullanicisiId { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;

    public List<SelectListItem> Klinikler { get; set; } = [];

    public List<SelectListItem> VeterinerHesaplari { get; set; } = [];
}
