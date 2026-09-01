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
  public TimeSpan Interval { get; set; } = Default;

  public static readonly TimeSpan Default = TimeSpan.FromSeconds(1);

  /// <summary>
  /// A zero or negative interval would spin the polling loop or stop it outright, so a
  /// misconfigured value falls back to the default cadence.
  /// </summary>
  public TimeSpan EffectiveInterval => Interval > TimeSpan.Zero ? Interval : Default;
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
      ComputerSnapshotDto? snapshot = null;
      try {
        snapshot = source.Capture();
      } catch (Exception exception) when (exception is not OperationCanceledException) {
        // a transient sysfs/procfs failure must not end monitoring; retry next interval
        logger.LogError(exception, "Capturing a sensor snapshot failed.");
      }

      if (snapshot is not null) {
        foreach (ISnapshotSink sink in sinks) {
          try {
            await sink.PublishAsync(snapshot, stoppingToken).ConfigureAwait(false);
          } catch (Exception exception) when (exception is not OperationCanceledException) {
            logger.LogError(exception, "Sink {Sink} failed to publish a snapshot.", sink.GetType().Name);
          }
        }
      }

      SensorPollingOptions current = options.CurrentValue;
      if (current.Interval != current.EffectiveInterval) {
        logger.LogWarning(
          "Polling interval {Interval} is not positive; using {Fallback} instead.",
          current.Interval, current.EffectiveInterval);
      }

      try {
        await Task.Delay(current.EffectiveInterval, stoppingToken).ConfigureAwait(false);
      } catch (OperationCanceledException) {
        return;
      }
    }
  }
}

public sealed class ConsoleSnapshotSink : ISnapshotSink {

  private readonly ILogger<ConsoleSnapshotSink> logger;

  public ConsoleSnapshotSink(ILogger<ConsoleSnapshotSink> logger) => this.logger = logger;

  public Task PublishAsync(ComputerSnapshotDto snapshot, CancellationToken cancellationToken) {
    logger.LogInformation(
      "Snapshot {Timestamp:O} from {Machine}: {Hardware} hardware node(s), {Sensors} sensor(s).",
      snapshot.TimestampUtc,
      snapshot.MachineName,
      snapshot.Hardware.Count,
      CountSensors(snapshot.Hardware));
    return Task.CompletedTask;
  }

  private static int CountSensors(IEnumerable<HardwareDto> hardware) {
    int count = 0;
    foreach (HardwareDto node in hardware)
      count += node.Sensors.Count + CountSensors(node.SubHardware);
    return count;
  }
}
