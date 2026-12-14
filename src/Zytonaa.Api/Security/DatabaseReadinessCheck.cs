using Microsoft.Extensions.Diagnostics.HealthChecks;
using Zytonaa.Api.Data;

namespace Zytonaa.Api.Security;

public sealed class DatabaseReadinessCheck(ZytonaaDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
        catch (Exception) { return HealthCheckResult.Unhealthy(); }
    }
}
