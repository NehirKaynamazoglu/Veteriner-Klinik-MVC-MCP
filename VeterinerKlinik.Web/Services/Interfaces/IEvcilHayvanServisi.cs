using VeterinerKlinik.Web.Models.Entities;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IEvcilHayvanServisi
{
    Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(string? sahipId);
    Task<EvcilHayvan?> HayvanGetirAsync(int id, string? sahipId);
    Task<bool> HayvanKaydetAsync(EvcilHayvan hayvan, IFormFile? foto, string? sahipId);
    Task SilAsync(int id, string? sahipId);
    Task<IReadOnlyList<AsiKaydi>> AsilariListeleAsync(string? sahipId, int? evcilHayvanId = null);
    Task<AsiKaydi?> AsiGetirAsync(int id, string? sahipId);
    Task<bool> AsiKaydetAsync(AsiKaydi asi, string? sahipId);
    Task<IReadOnlyList<UygulamaKullanicisi>> UyeHesaplariniListeleAsync();
    Task<IReadOnlyList<Veteriner>> AktifVeterinerleriListeleAsync();
}
