using System;
using System.Collections.Generic;
using OpenHardwareMonitor.Contracts;

namespace OpenHardwareMonitor.Api;

/// <summary>Supplies the most recent snapshot to the HTTP layer.</summary>
public interface ISnapshotProvider {

  ComputerSnapshotDto Current();
}

/// <summary>
/// Placeholder provider. TODO(Track D): subscribe to the Track C host (in-process sink
/// or broker subscription) instead of fabricating an empty snapshot.
/// </summary>
public sealed class StubSnapshotProvider : ISnapshotProvider {

  public ComputerSnapshotDto Current() => new() {
    MachineName = Environment.MachineName,
    TimestampUtc = DateTime.UtcNow,
  };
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
