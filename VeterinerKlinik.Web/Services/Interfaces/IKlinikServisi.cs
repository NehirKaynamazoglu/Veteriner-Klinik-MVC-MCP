using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IKlinikServisi
{
    Task<IReadOnlyList<Klinik>> ListeleAsync(bool aktifler);
    Task<Klinik?> GetirAsync(int id);
    Task<Klinik> KaydetAsync(Klinik klinik);
    Task SilAsync(int id);
}
