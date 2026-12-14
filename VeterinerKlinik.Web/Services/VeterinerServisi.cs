using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services;

public class VeterinerServisi(
    AppDbContext dbContext,
    UserManager<UygulamaKullanicisi> userManager) : IVeterinerServisi
{
    public async Task<IReadOnlyList<Veteriner>> ListeleAsync(bool aktifler) =>
        await dbContext.Veterinerler.AsNoTracking()
            .Include(item => item.Klinik)
            .Include(item => item.UygulamaKullanicisi)
            .Where(item => !aktifler || item.AktifMi)
            .OrderBy(item => item.AdSoyad)
            .ToListAsync();

    public async Task<SayfaliListe<Veteriner>> SayfaliListeleAsync(
        bool aktifler, string? arama, int sayfa, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Veterinerler.AsNoTracking()
            .Include(item => item.Klinik)
            .Include(item => item.UygulamaKullanicisi)
            .Where(item => !aktifler || item.AktifMi);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var pattern = SorguSayfalama.ILikeDeseni(arama);
            query = query.Where(item =>
                EF.Functions.ILike(item.AdSoyad, pattern, "\\")
                || EF.Functions.ILike(item.UzmanlikAlani, pattern, "\\")
                || (item.UygulamaKullanicisi.Email != null
                    && EF.Functions.ILike(item.UygulamaKullanicisi.Email, pattern, "\\")));
        }

        return await SorguSayfalama.SayfalaAsync(
            query.OrderBy(item => item.AdSoyad), arama, sayfa, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<Veteriner>> HizmeteGoreListeleAsync(
        int hizmetId, string? kullaniciId = null) =>
        await dbContext.Veterinerler.AsNoTracking()
            .Where(item => item.AktifMi
                && (kullaniciId == null || item.UygulamaKullanicisiId == kullaniciId)
                && item.VeterinerHizmetler.Any(match =>
                    match.HizmetId == hizmetId && match.Hizmet.AktifMi))
            .OrderBy(item => item.AdSoyad)
            .ToListAsync();

    public Task<Veteriner?> GetirAsync(int id) =>
        dbContext.Veterinerler.AsNoTracking()
            .Include(item => item.Klinik)
            .FirstOrDefaultAsync(item => item.Id == id);

    public Task<Veteriner?> YetkiliVeterineriGetirAsync(int veterinerId, string? kullaniciId, bool yoneticiMi) =>
        dbContext.Veterinerler.AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.Id == veterinerId
                && (yoneticiMi || (kullaniciId != null && item.UygulamaKullanicisiId == kullaniciId)));

    public async Task<IReadOnlyList<UygulamaKullanicisi>> VeterinerHesaplariniListeleAsync(string? mevcutHesapId = null)
    {
        var users = await userManager.GetUsersInRoleAsync("Veteriner");
        var linkedIds = await dbContext.Veterinerler
            .Where(item => item.UygulamaKullanicisiId != mevcutHesapId)
            .Select(item => item.UygulamaKullanicisiId)
            .ToListAsync();
        return users.Where(user => user.Id == mevcutHesapId || !linkedIds.Contains(user.Id))
            .OrderBy(user => user.Ad)
            .ThenBy(user => user.Soyad)
            .ToList();
    }

    public async Task<Veteriner> KaydetAsync(Veteriner veteriner)
    {
        var hasClinic = await dbContext.Klinikler.AnyAsync(item => item.Id == veteriner.KlinikId && item.AktifMi);
        var user = await userManager.FindByIdAsync(veteriner.UygulamaKullanicisiId);
        if (!hasClinic || user is null || !await userManager.IsInRoleAsync(user, "Veteriner"))
        {
            throw new InvalidOperationException("Aktif klinik ve Veteriner rolünde bir hesap seçilmelidir.");
        }

        var alreadyLinked = await dbContext.Veterinerler.AnyAsync(item =>
            item.UygulamaKullanicisiId == veteriner.UygulamaKullanicisiId && item.Id != veteriner.Id);
        if (alreadyLinked)
        {
            throw new InvalidOperationException("Bu hesap başka bir veteriner profiline bağlı.");
        }

        if (veteriner.Id == 0)
        {
            dbContext.Veterinerler.Add(veteriner);
        }
        else
        {
            dbContext.Veterinerler.Update(veteriner);
        }

        await dbContext.SaveChangesAsync();
        return veteriner;
    }

    public async Task SilAsync(int id)
    {
        var veteriner = await dbContext.Veterinerler.FirstOrDefaultAsync(item => item.Id == id)
            ?? throw new InvalidOperationException("Veteriner bulunamadı.");
        if (await dbContext.Randevular.AnyAsync(item => item.VeterinerId == id)
            || await dbContext.AsiKayitlari.AnyAsync(item => item.VeterinerId == id)
            || await dbContext.VeterinerHizmetler.AnyAsync(item => item.VeterinerId == id)
            || await dbContext.VeterinerMusaitlikleri.AnyAsync(item => item.VeterinerId == id))
        {
            throw new InvalidOperationException(
                "Bu veterinere bağlı randevu, aşı kaydı, hizmet veya müsaitlik bulunduğundan profil silinemez.");
        }

        dbContext.Veterinerler.Remove(veteriner);
        await dbContext.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<VeterinerMusaitlik>> MusaitlikleriListeleAsync(int veterinerId) =>
        await dbContext.VeterinerMusaitlikleri.AsNoTracking()
            .Where(item => item.VeterinerId == veterinerId && item.AktifMi)
            .OrderBy(item => item.Gun)
            .ThenBy(item => item.BaslangicSaati)
            .ToListAsync();

    public async Task<bool> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik)
    {
        var veterinarian = await dbContext.Veterinerler
            .Include(item => item.Klinik)
            .FirstOrDefaultAsync(item => item.Id == musaitlik.VeterinerId && item.AktifMi);
        if (veterinarian is null
            || !Enum.IsDefined(musaitlik.Gun)
            || musaitlik.BaslangicSaati >= musaitlik.BitisSaati
            || (!musaitlik.NobetciMi
                && (musaitlik.BaslangicSaati < veterinarian.Klinik.AcilisSaati
                    || musaitlik.BitisSaati > veterinarian.Klinik.KapanisSaati)))
        {
            return false;
        }

        var conflicts = await dbContext.VeterinerMusaitlikleri.AnyAsync(item =>
            item.VeterinerId == musaitlik.VeterinerId
            && item.Gun == musaitlik.Gun
            && item.AktifMi
            && musaitlik.BaslangicSaati < item.BitisSaati
            && musaitlik.BitisSaati > item.BaslangicSaati);
        if (conflicts)
        {
            return false;
        }

        dbContext.VeterinerMusaitlikleri.Add(musaitlik);
        await dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MusaitlikPasifeAlAsync(int musaitlikId, int veterinerId)
    {
        var musaitlik = await dbContext.VeterinerMusaitlikleri.FirstOrDefaultAsync(item =>
            item.Id == musaitlikId && item.VeterinerId == veterinerId && item.AktifMi);
        if (musaitlik is null)
        {
            return false;
        }

        musaitlik.AktifMi = false;
        await dbContext.SaveChangesAsync();
        return true;
    }
}
