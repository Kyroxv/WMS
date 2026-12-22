using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces;

namespace WMS.Infrastructure.Persistence;

public sealed class ProfileGroupRepository : IProfileGroupRepository
{
    private readonly WmsDbContext _db;

    public ProfileGroupRepository(WmsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProfileGroup>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.ProfileGroups
            .OrderBy(g => g.SortOrder)
            .ThenBy(g => g.Name)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<ProfileGroup?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.ProfileGroups.FirstOrDefaultAsync(g => g.Id == id, ct);
    }

    public async Task AddAsync(ProfileGroup group, CancellationToken ct = default)
    {
        group.CreatedAtUtc = DateTimeOffset.UtcNow;
        group.UpdatedAtUtc = DateTimeOffset.UtcNow;
        _db.ProfileGroups.Add(group);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ProfileGroup group, CancellationToken ct = default)
    {
        group.UpdatedAtUtc = DateTimeOffset.UtcNow;
        var existing = await _db.ProfileGroups.FirstOrDefaultAsync(g => g.Id == group.Id, ct);
        if (existing is null)
        {
            _db.ProfileGroups.Add(group);
        }
        else
        {
            _db.Entry(existing).CurrentValues.SetValues(group);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var existing = await _db.ProfileGroups.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (existing is not null)
        {
            _db.ProfileGroups.Remove(existing);
            await _db.SaveChangesAsync(ct);
        }
    }
}
