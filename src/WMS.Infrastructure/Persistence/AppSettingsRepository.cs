using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces;

namespace WMS.Infrastructure.Persistence;

public sealed class AppSettingsRepository : IAppSettingsRepository
{
    private readonly WmsDbContext _db;

    public AppSettingsRepository(WmsDbContext db)
    {
        _db = db;
    }

    public async Task<AppSettings> GetAsync(CancellationToken ct = default)
    {
        var settings = await _db.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == 1, ct);
        return settings ?? new AppSettings { Id = 1 };
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken ct = default)
    {
        settings.Id = 1;
        settings.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var existing = await _db.AppSettings.FirstOrDefaultAsync(s => s.Id == 1, ct);
        if (existing is null)
        {
            _db.AppSettings.Add(settings);
        }
        else
        {
            _db.Entry(existing).CurrentValues.SetValues(settings);
        }

        await _db.SaveChangesAsync(ct);
    }
}
