using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenHardwareMonitor.Contracts;

namespace OpenHardwareMonitor.Observability;

/// <summary>
/// Single source of the instrumentation names used across the repository. Replaces the
/// ad-hoc text reporting (<c>GetReport()</c>), the CSV logger and the crash-form POST.
/// </summary>
public static class Telemetry {

  public const string ActivitySourceName = "OpenHardwareMonitor";
  public const string MeterName = "OpenHardwareMonitor";

  public static readonly ActivitySource ActivitySource = new(ActivitySourceName);

  public static readonly Meter Meter = new(MeterName);
}

/// <summary>
/// Turns a <see cref="ComputerSnapshotDto"/> into OpenTelemetry metrics: one gauge per
/// sensor type, tagged with hardware and sensor identity.
/// </summary>
public sealed class SensorMetricRecorder {

  private readonly Histogram<double> readings = Telemetry.Meter.CreateHistogram<double>(
    "ohm.sensor.reading",
    unit: "1",
    description: "Sensor readings by hardware and sensor type.");

  public void Record(ComputerSnapshotDto snapshot) {
    foreach (HardwareDto hardware in snapshot.Hardware)
      Record(hardware, snapshot.MachineName);
  }

  private void Record(HardwareDto hardware, string? machineName) {
    foreach (SensorDto sensor in hardware.Sensors) {
      if (sensor.Value is not { } value)
        continue;

      readings.Record(
        value,
        new KeyValuePair<string, object?>("machine", machineName),
        new KeyValuePair<string, object?>("hardware", hardware.Name),
        new KeyValuePair<string, object?>("hardware.type", hardware.HardwareType),
        new KeyValuePair<string, object?>("sensor", sensor.Name),
        new KeyValuePair<string, object?>("sensor.type", sensor.SensorType.ToString()));
    }

    foreach (HardwareDto child in hardware.SubHardware)
      Record(child, machineName);
  }
}
