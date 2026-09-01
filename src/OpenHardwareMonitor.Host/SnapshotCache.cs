using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenHardwareMonitor.Contracts;

namespace OpenHardwareMonitor.Host;

/// <summary>
/// Sink that keeps the latest snapshot in memory so an in-process reader (the HTTP layer)
/// can serve it without touching the hardware itself.
/// </summary>
public sealed class SnapshotCache : ISnapshotSink {

  private volatile ComputerSnapshotDto? latest;

  public ComputerSnapshotDto? Latest => latest;

  public Task PublishAsync(ComputerSnapshotDto snapshot, CancellationToken cancellationToken) {
    latest = snapshot;
    return Task.CompletedTask;
  }
}

public static class SensorHostServiceCollectionExtensions {

  /// <summary>
  /// Registers the polling loop with the live <see cref="ComputerSnapshotSource"/> and a
  /// <see cref="SnapshotCache"/> sink.
  /// </summary>
  public static IServiceCollection AddSensorPolling(
    this IServiceCollection services, IConfiguration configuration) {
    services.Configure<SensorPollingOptions>(configuration.GetSection("SensorPolling"));
    services.AddSingleton<ISensorSnapshotSource, ComputerSnapshotSource>();
    services.AddSingleton<SnapshotCache>();
    services.AddSingleton<ISnapshotSink>(provider => provider.GetRequiredService<SnapshotCache>());
    services.AddHostedService<SensorPollingService>();
    return services;
  }
}
