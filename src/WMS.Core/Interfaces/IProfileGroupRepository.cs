using WMS.Core.Entities;

namespace WMS.Core.Interfaces;

public interface IProfileGroupRepository
{
    Task<IReadOnlyList<ProfileGroup>> GetAllAsync(CancellationToken ct = default);
    Task<ProfileGroup?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(ProfileGroup group, CancellationToken ct = default);
    Task UpdateAsync(ProfileGroup group, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
