using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Web.Models.Entities;

// Giriş hesabının Identity bilgilerine uygulamadaki ad, soyad ve hayvan bağlantılarını ekler.
public class UygulamaKullanicisi : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string Ad { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Soyad { get; set; } = string.Empty;

    public DateTime KayitTarihi { get; set; } = DateTime.UtcNow;

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
