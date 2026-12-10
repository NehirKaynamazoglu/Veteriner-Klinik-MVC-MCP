using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRaporServisi
{
    Task<RaporViewModel> RaporuGetirAsync();
}
