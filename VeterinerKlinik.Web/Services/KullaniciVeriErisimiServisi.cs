using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public sealed class KullaniciVeriErisimiServisi(AppDbContext dbContext) : IKullaniciVeriErisimiServisi
{
    public IQueryable<EvcilHayvan> ErisimliHayvanlar(string? kullaniciId, string rol)
    {
        var query = dbContext.EvcilHayvanlar.AsQueryable();
        if (rol == KullaniciRolleri.Admin)
        {
            return query;
        }

        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return query.Where(_ => false);
        }

        return rol switch
        {
            KullaniciRolleri.Uye => query.Where(item => item.SahipId == kullaniciId),
            KullaniciRolleri.Veteriner => query.Where(item =>
                dbContext.Randevular.Any(randevu =>
                    randevu.EvcilHayvanId == item.Id
                    && randevu.Veteriner.UygulamaKullanicisiId == kullaniciId)),
            _ => query.Where(_ => false)
        };
    }

    public IQueryable<Randevu> ErisimliRandevular(string? kullaniciId, string rol)
    {
        var query = dbContext.Randevular.AsQueryable();
        if (rol == KullaniciRolleri.Admin)
        {
            return query;
        }

        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return query.Where(_ => false);
        }

        return rol switch
        {
            KullaniciRolleri.Veteriner => query.Where(item =>
                item.Veteriner.UygulamaKullanicisiId == kullaniciId),
            KullaniciRolleri.Uye => query.Where(item =>
                item.EvcilHayvan.SahipId == kullaniciId),
            _ => query.Where(_ => false)
        };
    }
}
