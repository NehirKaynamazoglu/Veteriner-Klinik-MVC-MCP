using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Veteriner detay sayfasına profil, müsaitlikler ve düzenleme yetkilerini gönderir.
public class VeterinerDetayViewModel
{
    public Veteriner Veteriner { get; set; } = null!;

    public List<VeterinerMusaitlik> Musaitlikler { get; set; } = [];

    public bool MusaitlikDuzenleyebilir { get; set; }

    public bool ProfilDuzenleyebilir { get; set; }
}
