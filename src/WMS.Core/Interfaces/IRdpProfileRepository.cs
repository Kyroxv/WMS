using WMS.Core.Entities;

namespace WMS.Core.Interfaces;

public interface IRdpProfileRepository
{
    Task<IReadOnlyList<RdpProfile>> GetAllAsync(CancellationToken ct = default);
    Task<RdpProfile?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<RdpProfile>> SearchAsync(string query, CancellationToken ct = default);
    Task AddAsync(RdpProfile profile, CancellationToken ct = default);
    Task UpdateAsync(RdpProfile profile, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
    Task MarkConnectedAsync(Guid id, DateTimeOffset connectedAtUtc, CancellationToken ct = default);
}
