using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IRaporServisi
{
    // Kullanıcı id'si ve rolüne göre görebileceği rapor verilerini hazırlar.
    Task<RaporViewModel> RaporuGetirAsync(
        string kullaniciId, string rol, CancellationToken cancellationToken = default);
}
