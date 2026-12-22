using WMS.Core.Entities;

namespace WMS.Core.Interfaces;

public interface IAppSettingsRepository
{
    Task<AppSettings> GetAsync(CancellationToken ct = default);
    Task SaveAsync(AppSettings settings, CancellationToken ct = default);
}
