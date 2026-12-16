using Amediccal.Web.Models;

namespace Amediccal.Web.Services;

public interface IDatabaseHealthService
{
    Task<DatabaseHealthStatus> CheckAsync(CancellationToken cancellationToken = default);
}
