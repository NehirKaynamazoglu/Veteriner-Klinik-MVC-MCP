namespace VeterinerKlinik.Web.Models.Entities;

// Bir veterinerin hangi hizmetleri sunabildiğini eşleştiren bağlantı kaydıdır.
public class VeterinerHizmet
{
    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }

    public Hizmet Hizmet { get; set; } = null!;
}
