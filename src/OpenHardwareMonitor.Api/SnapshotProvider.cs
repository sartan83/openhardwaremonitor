using System;
using System.Collections.Generic;
using OpenHardwareMonitor.Contracts;
using OpenHardwareMonitor.Host;

namespace OpenHardwareMonitor.Api;

/// <summary>Supplies the most recent snapshot to the HTTP layer.</summary>
public interface ISnapshotProvider {

  ComputerSnapshotDto Current();
}

/// <summary>
/// Reads the snapshot published by the in-process polling service; falls back to a live
/// capture until the first poll has completed.
/// </summary>
public sealed class HostSnapshotProvider : ISnapshotProvider {

  private readonly SnapshotCache cache;
  private readonly ISensorSnapshotSource source;

  public HostSnapshotProvider(SnapshotCache cache, ISensorSnapshotSource source) {
    this.cache = cache;
    this.source = source;
  }

  public ComputerSnapshotDto Current() => cache.Latest ?? source.Capture();
}

public static class SnapshotExtensions {

  /// <summary>Flattens the hardware tree into the sensor list the SPA renders.</summary>
  public static IReadOnlyList<SensorDto> Flatten(this ComputerSnapshotDto snapshot) {
    List<SensorDto> sensors = new();
    Collect(snapshot.Hardware, sensors);
    return sensors;
  }

  private static void Collect(IEnumerable<HardwareDto> hardware, List<SensorDto> sensors) {
    foreach (HardwareDto node in hardware) {
      sensors.AddRange(node.Sensors);
      Collect(node.SubHardware, sensors);
    }
  }
}
