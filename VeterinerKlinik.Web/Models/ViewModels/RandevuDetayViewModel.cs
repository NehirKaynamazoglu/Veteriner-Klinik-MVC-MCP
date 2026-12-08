using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class RandevuDetayViewModel
{
    public Randevu Randevu { get; set; } = null!;

    public bool YoneticiMi { get; set; }

    public bool VeterinerMi { get; set; }
}
