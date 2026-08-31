using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace OpenHardwareMonitor.Observability;

public static class ObservabilityExtensions {

  /// <summary>
  /// Registers logging, metrics and tracing for any OpenHardwareMonitor process (host,
  /// API, messaging producers). Exporter endpoints come from the standard
  /// <c>OTEL_EXPORTER_OTLP_*</c> environment variables.
  /// </summary>
  public static IServiceCollection AddOpenHardwareMonitorObservability(
    this IServiceCollection services,
    string serviceName) {
    services.AddSingleton<SensorMetricRecorder>();

    services.AddOpenTelemetry()
      .ConfigureResource(resource => resource.AddService(serviceName))
      .WithMetrics(metrics => metrics
        .AddMeter(Telemetry.MeterName)
        .AddRuntimeInstrumentation()
        .AddOtlpExporter())
      .WithTracing(tracing => tracing
        .AddSource(Telemetry.ActivitySourceName)
        .AddOtlpExporter());

    return services;
  }
}
