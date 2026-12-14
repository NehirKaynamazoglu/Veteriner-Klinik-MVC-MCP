using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRaporServisi
{
    Task<RaporViewModel> RaporuGetirAsync(
        string kullaniciId, string rol, CancellationToken cancellationToken = default);
}
