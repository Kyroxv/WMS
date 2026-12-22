using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;

namespace WMS.Infrastructure.Persistence;

/// <summary>
/// Contexto EF Core para armazenamento local em SQLite (perfis RDP, grupos e preferências).
/// </summary>
public sealed class WmsDbContext : DbContext
{
    public WmsDbContext(DbContextOptions<WmsDbContext> options) : base(options)
    {
    }

    public DbSet<RdpProfile> RdpProfiles => Set<RdpProfile>();
    public DbSet<ProfileGroup> ProfileGroups => Set<ProfileGroup>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProfileGroup>(entity =>
        {
            entity.HasKey(g => g.Id);
            entity.Property(g => g.Name).IsRequired().HasMaxLength(100);
            entity.Property(g => g.Description).HasMaxLength(300);
            entity.HasIndex(g => g.Name).IsUnique();
        });

        modelBuilder.Entity<RdpProfile>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(120);
            entity.Property(p => p.Host).IsRequired().HasMaxLength(255);
            entity.Property(p => p.Username).HasMaxLength(128);
            entity.Property(p => p.Domain).HasMaxLength(128);
            entity.Property(p => p.Notes).HasMaxLength(1000);

            entity.HasOne(p => p.Group)
                .WithMany(g => g.Profiles)
                .HasForeignKey(p => p.GroupId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AppSettings>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Theme).IsRequired().HasMaxLength(32);
            entity.Property(s => s.DefaultRdpExportDirectory).HasMaxLength(512);
        });
    }
}
