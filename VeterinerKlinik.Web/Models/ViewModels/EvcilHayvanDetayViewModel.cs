using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Models.ViewModels;

// Hayvan detay sayfasındaki kayıtla beraber yöneticiye özel görünürlük bilgisini taşır.
public class EvcilHayvanDetayViewModel
{
    public EvcilHayvan Hayvan { get; set; } = null!;

    public bool YoneticiMi { get; set; }
}
