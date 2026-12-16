using CompanyName.MyMeetings.BuildingBlocks.Application.Observability;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace CompanyName.MyMeetings.API.Configuration;

internal static class Observability
{
    public static void AddMeetingsObservability(this IServiceCollection services, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            return;
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("mymeetings-api"))
            .WithTracing(traces => traces
                .AddAspNetCoreInstrumentation()
                .AddSource(MeetingsTelemetry.Name)
                .AddOtlpExporter())
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddRuntimeInstrumentation()
                .AddMeter(MeetingsTelemetry.Name)
                .AddOtlpExporter());
    }
}
