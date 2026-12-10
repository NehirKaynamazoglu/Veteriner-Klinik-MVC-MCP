using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Models.ViewModels;

public sealed class VeterinerHizmetTalepViewModel
{
    [Required(ErrorMessage = "Bir hizmet seçiniz.")]
    [Display(Name = "Talep edilecek hizmet")]
    public int? HizmetId { get; set; }

    public IReadOnlyList<SelectListItem> Hizmetler { get; set; } = [];

    public IReadOnlyList<VeterinerHizmetTalebi> Taleplerim { get; set; } = [];
}
