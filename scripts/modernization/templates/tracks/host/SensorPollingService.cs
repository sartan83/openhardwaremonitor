using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenHardwareMonitor.Contracts;

namespace OpenHardwareMonitor.Host;

public sealed class SensorPollingOptions {

  /// <summary>Polling interval; mirrors the GUI's <c>timer_Tick</c> interval.</summary>
  public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(1);
}

/// <summary>Produces a snapshot of the machine's sensors.</summary>
public interface ISensorSnapshotSource {

  ComputerSnapshotDto Capture();
}

/// <summary>Consumes snapshots (console, API cache, broker, telemetry exporter, ...).</summary>
public interface ISnapshotSink {

  Task PublishAsync(ComputerSnapshotDto snapshot, CancellationToken cancellationToken);
}

/// <summary>
/// UI-less replacement for the <c>GUI/MainForm.cs</c> <c>timer_Tick</c> loop: it owns the
/// polling cadence and fans each snapshot out to the registered sinks.
/// </summary>
public sealed class SensorPollingService : BackgroundService {

  private readonly ISensorSnapshotSource source;
  private readonly IEnumerable<ISnapshotSink> sinks;
  private readonly IOptionsMonitor<SensorPollingOptions> options;
  private readonly ILogger<SensorPollingService> logger;

  public SensorPollingService(
    ISensorSnapshotSource source,
    IEnumerable<ISnapshotSink> sinks,
    IOptionsMonitor<SensorPollingOptions> options,
    ILogger<SensorPollingService> logger) {
    this.source = source;
    this.sinks = sinks;
    this.options = options;
    this.logger = logger;
  }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
    while (!stoppingToken.IsCancellationRequested) {
      ComputerSnapshotDto snapshot = source.Capture();

      foreach (ISnapshotSink sink in sinks) {
        try {
          await sink.PublishAsync(snapshot, stoppingToken).ConfigureAwait(false);
        } catch (Exception exception) when (exception is not OperationCanceledException) {
          logger.LogError(exception, "Sink {Sink} failed to publish a snapshot.", sink.GetType().Name);
        }
      }

      try {
        await Task.Delay(options.CurrentValue.Interval, stoppingToken).ConfigureAwait(false);
      } catch (OperationCanceledException) {
        return;
      }
    }
  }
}

/// <summary>
/// Placeholder source. TODO(Track C): replace with the real <c>Computer</c> traversal
/// once Track A has retargeted OpenHardwareMonitorLib to net8.0.
/// </summary>
public sealed class StubSensorSnapshotSource : ISensorSnapshotSource {

  public ComputerSnapshotDto Capture() => new() {
    MachineName = Environment.MachineName,
    TimestampUtc = DateTime.UtcNow,
  };
}

public sealed class ConsoleSnapshotSink : ISnapshotSink {

  private readonly ILogger<ConsoleSnapshotSink> logger;

  public ConsoleSnapshotSink(ILogger<ConsoleSnapshotSink> logger) => this.logger = logger;

  public Task PublishAsync(ComputerSnapshotDto snapshot, CancellationToken cancellationToken) {
    logger.LogInformation(
      "Snapshot {Timestamp:O} from {Machine} with {Count} hardware nodes.",
      snapshot.TimestampUtc,
      snapshot.MachineName,
      snapshot.Hardware.Count);
    return Task.CompletedTask;
  }
}
