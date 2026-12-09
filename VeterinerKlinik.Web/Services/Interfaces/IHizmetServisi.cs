using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IHizmetServisi
{
    Task<IReadOnlyList<Hizmet>> ListeleAsync(bool aktifler);
    Task<Hizmet?> GetirAsync(int id);
    Task<Hizmet> KaydetAsync(Hizmet hizmet);
    Task SilAsync(int id);
}
