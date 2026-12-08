using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class VeterinerDetayViewModel
{
    public Veteriner Veteriner { get; set; } = null!;

    public List<VeterinerMusaitlik> Musaitlikler { get; set; } = [];

    public bool MusaitlikDuzenleyebilir { get; set; }

    public bool ProfilDuzenleyebilir { get; set; }
}
