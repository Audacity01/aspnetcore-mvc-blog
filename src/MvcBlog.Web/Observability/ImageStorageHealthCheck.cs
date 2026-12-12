using Microsoft.Extensions.Diagnostics.HealthChecks;
using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Observability;

/// <summary>Readiness check for the configured image store (local folder or blob container).</summary>
public sealed class ImageStorageHealthCheck(IImageStorage storage) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await storage.CheckAvailabilityAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, "Image storage is not reachable.", ex);
        }
    }
}
