using Microsoft.EntityFrameworkCore;
using WMS.Licensing.Api.Entities;

namespace WMS.Licensing.Api.Data;

public sealed class LicensingDbContext : DbContext
{
    public LicensingDbContext(DbContextOptions<LicensingDbContext> options) : base(options)
    {
    }

    public DbSet<LicenseKeyEntity> LicenseKeys => Set<LicenseKeyEntity>();
    public DbSet<InstallationActivationEntity> Activations => Set<InstallationActivationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LicenseKeyEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.KeyHash).IsRequired().HasMaxLength(128);
            entity.Property(e => e.KeyMask).IsRequired().HasMaxLength(32);
            entity.HasIndex(e => e.KeyHash).IsUnique();
        });

        modelBuilder.Entity<InstallationActivationEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.InstallationId).IsRequired().HasMaxLength(64);
            entity.HasIndex(e => new { e.LicenseKeyId, e.InstallationId }).IsUnique();

            entity.HasOne(e => e.LicenseKey)
                .WithMany(l => l.Activations)
                .HasForeignKey(e => e.LicenseKeyId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
