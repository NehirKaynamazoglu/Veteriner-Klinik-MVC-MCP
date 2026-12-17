using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinik.Web.Models.Entities;

// Hayvanın sahibini, temel özelliklerini ve bağlı aşı/randevu kayıtlarını tutar.
public class EvcilHayvan
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;

    public UygulamaKullanicisi Sahip { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Ad { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Tur { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Irk { get; set; }

    public DateOnly? DogumTarihi { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? Kilo { get; set; }

    [MaxLength(30)]
    public string? Cinsiyet { get; set; }

    [MaxLength(500)]
    public string? FotoYolu { get; set; }

    [MaxLength(2000)]
    public string? Notlar { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
