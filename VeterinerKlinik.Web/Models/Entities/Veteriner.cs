using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

// Veterinerin profilini, çalıştığı kliniği, hesabını ve hizmet/müsaitlik bağlantılarını tutar.
public class Veteriner
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Biyografi { get; set; }

    public int KlinikId { get; set; }

    public Klinik Klinik { get; set; } = null!;

    [Required]
    public string UygulamaKullanicisiId { get; set; } = string.Empty;

    public UygulamaKullanicisi UygulamaKullanicisi { get; set; } = null!;

    public bool AktifMi { get; set; } = true;

    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
