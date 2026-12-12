using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using MvcBlog.Web.Data;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MvcBlog.Web.Observability;

public static class ObservabilityExtensions
{
    public const string ServiceName = "aspnetcore-mvc-blog";
    private const string ReadyTag = "ready";

    /// <summary>
    /// OpenTelemetry traces, metrics and logs for ASP.NET Core, HttpClient and SqlClient. Exporters switch on from
    /// configuration only: OTLP when <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> is set (the Aspire dashboard in
    /// docker compose), Azure Monitor when <c>APPLICATIONINSIGHTS_CONNECTION_STRING</c> is set (App Service).
    /// </summary>
    public static WebApplicationBuilder AddObservability(this WebApplicationBuilder builder)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var openTelemetry = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(ServiceName))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options => options.Filter = context => !IsNoise(context.Request.Path))
                .AddHttpClientInstrumentation()
                .AddSqlClientInstrumentation())
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddMeter("System.Runtime"));

        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            openTelemetry.UseOtlpExporter();
        }

        if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
        {
            openTelemetry.UseAzureMonitor();
        }

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<BlogDbContext>("database", tags: [ReadyTag])
            .AddCheck<ImageStorageHealthCheck>("storage", tags: [ReadyTag]);

        return builder;
    }

    /// <summary>Health probes and static files would drown the interesting traces.</summary>
    private static bool IsNoise(PathString path) =>
        path.StartsWithSegments("/health")
        || path.StartsWithSegments("/lib")
        || path.StartsWithSegments("/css")
        || path.StartsWithSegments("/js")
        || path.StartsWithSegments("/favicon.ico");

    /// <summary>
    /// <c>/health/live</c>: the process is up (no dependencies checked, so a database outage does not restart it).
    /// <c>/health/ready</c>: the database and image storage answer.
    /// </summary>
    public static WebApplication MapHealthEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });
        return app;
    }
}
