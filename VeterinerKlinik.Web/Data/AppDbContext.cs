using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<UygulamaKullanicisi>(options)
{
    // Bu DbSet'ler uygulamadaki varlıkları veritabanı tabloları gibi sorgulamamızı sağlar.
    public DbSet<Klinik> Klinikler => Set<Klinik>();

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();

    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();

    public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();

    public DbSet<VeterinerHizmetTalebi> VeterinerHizmetTalepleri => Set<VeterinerHizmetTalebi>();

    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();

    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();

    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();

    public DbSet<Randevu> Randevular => Set<Randevu>();

    // Burada tablolar arasındaki ilişkileri ve para/kilo gibi sayısal alanların saklanma biçimini tanımlıyoruz.
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<VeterinerHizmet>()
            .HasKey(veterinerHizmet => new { veterinerHizmet.VeterinerId, veterinerHizmet.HizmetId });

        builder.Entity<Hizmet>()
            .Property(hizmet => hizmet.Ucret)
            .HasPrecision(10, 2);

        builder.Entity<Randevu>()
            .Property(randevu => randevu.Ucret)
            .HasPrecision(10, 2);

        builder.Entity<EvcilHayvan>()
            .Property(evcilHayvan => evcilHayvan.Kilo)
            .HasPrecision(5, 2);

        builder.Entity<Veteriner>()
            .HasOne(veteriner => veteriner.Klinik)
            .WithMany(klinik => klinik.Veterinerler)
            .HasForeignKey(veteriner => veteriner.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veteriner>()
            .HasOne(veteriner => veteriner.UygulamaKullanicisi)
            .WithOne()
            .HasForeignKey<Veteriner>(veteriner => veteriner.UygulamaKullanicisiId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VeterinerHizmet>()
            .HasOne(veterinerHizmet => veterinerHizmet.Veteriner)
            .WithMany(veteriner => veteriner.VeterinerHizmetler)
            .HasForeignKey(veterinerHizmet => veterinerHizmet.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VeterinerHizmet>()
            .HasOne(veterinerHizmet => veterinerHizmet.Hizmet)
            .WithMany(hizmet => hizmet.VeterinerHizmetler)
            .HasForeignKey(veterinerHizmet => veterinerHizmet.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VeterinerHizmetTalebi>()
            .HasOne(talep => talep.Veteriner)
            .WithMany()
            .HasForeignKey(talep => talep.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VeterinerHizmetTalebi>()
            .HasOne(talep => talep.Hizmet)
            .WithMany()
            .HasForeignKey(talep => talep.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VeterinerMusaitlik>()
            .HasOne(musaitlik => musaitlik.Veteriner)
            .WithMany(veteriner => veteriner.Musaitlikler)
            .HasForeignKey(musaitlik => musaitlik.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<EvcilHayvan>()
            .HasOne(evcilHayvan => evcilHayvan.Sahip)
            .WithMany(sahip => sahip.EvcilHayvanlar)
            .HasForeignKey(evcilHayvan => evcilHayvan.SahipId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AsiKaydi>()
            .HasOne(asiKaydi => asiKaydi.EvcilHayvan)
            .WithMany(evcilHayvan => evcilHayvan.AsiKayitlari)
            .HasForeignKey(asiKaydi => asiKaydi.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<AsiKaydi>()
            .HasOne(asiKaydi => asiKaydi.Veteriner)
            .WithMany()
            .HasForeignKey(asiKaydi => asiKaydi.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(randevu => randevu.EvcilHayvan)
            .WithMany(evcilHayvan => evcilHayvan.Randevular)
            .HasForeignKey(randevu => randevu.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(randevu => randevu.Veteriner)
            .WithMany(veteriner => veteriner.Randevular)
            .HasForeignKey(randevu => randevu.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(randevu => randevu.Hizmet)
            .WithMany(hizmet => hizmet.Randevular)
            .HasForeignKey(randevu => randevu.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
