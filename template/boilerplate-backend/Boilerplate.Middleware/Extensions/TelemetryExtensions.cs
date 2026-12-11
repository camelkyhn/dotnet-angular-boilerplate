using Boilerplate.Middleware.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Boilerplate.Middleware.Extensions
{
    public static class TelemetryExtensions
    {
        public static void AddTelemetry(this IHostApplicationBuilder builder)
        {
            if (string.IsNullOrWhiteSpace(builder.Configuration[Telemetry.ExporterEndpoint]))
            {
                return;
            }

            builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(builder.Environment.ApplicationName))
                .WithTracing(tracing => tracing
                    .AddSource(Telemetry.SourceName, Telemetry.NpgsqlSourceName)
                    .AddAspNetCoreInstrumentation(options => options.Filter = IsTraced)
                    .AddHttpClientInstrumentation())
                .WithMetrics(metrics => metrics
                    .AddMeter(Telemetry.SourceName, Telemetry.NpgsqlSourceName, Telemetry.RuntimeMeterName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation())
                .WithLogging(_ => { }, options =>
                {
                    options.IncludeFormattedMessage = true;
                    options.IncludeScopes = true;
                })
                .UseOtlpExporter();
        }

        private static bool IsTraced(HttpContext context)
        {
            return context.Request.Path != Health.LivePath && context.Request.Path != Health.ReadyPath;
        }
    }
}