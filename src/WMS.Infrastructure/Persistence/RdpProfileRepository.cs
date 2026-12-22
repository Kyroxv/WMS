using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces;

namespace WMS.Infrastructure.Persistence;

public sealed class RdpProfileRepository : IRdpProfileRepository
{
    private readonly WmsDbContext _db;

    public RdpProfileRepository(WmsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<RdpProfile>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.RdpProfiles
            .Include(p => p.Group)
            .OrderBy(p => p.Name)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<RdpProfile?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.RdpProfiles
            .Include(p => p.Group)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IReadOnlyList<RdpProfile>> SearchAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return await GetAllAsync(ct);
        }

        var term = query.Trim().ToLowerInvariant();
        return await _db.RdpProfiles
            .Include(p => p.Group)
            .Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Host.ToLower().Contains(term) ||
                (p.Username != null && p.Username.ToLower().Contains(term)) ||
                (p.Group != null && p.Group.Name.ToLower().Contains(term)))
            .OrderBy(p => p.Name)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task AddAsync(RdpProfile profile, CancellationToken ct = default)
    {
        profile.CreatedAtUtc = DateTimeOffset.UtcNow;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        _db.RdpProfiles.Add(profile);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(RdpProfile profile, CancellationToken ct = default)
    {
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        var existing = await _db.RdpProfiles.FirstOrDefaultAsync(p => p.Id == profile.Id, ct);
        if (existing is null)
        {
            _db.RdpProfiles.Add(profile);
        }
        else
        {
            _db.Entry(existing).CurrentValues.SetValues(profile);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var existing = await _db.RdpProfiles.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (existing is not null)
        {
            _db.RdpProfiles.Remove(existing);
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task MarkConnectedAsync(Guid id, DateTimeOffset connectedAtUtc, CancellationToken ct = default)
    {
        var existing = await _db.RdpProfiles.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (existing is not null)
        {
            existing.LastConnectedAtUtc = connectedAtUtc;
            await _db.SaveChangesAsync(ct);
        }
    }
}
