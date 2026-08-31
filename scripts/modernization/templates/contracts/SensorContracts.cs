using System;
using System.Collections.Generic;

namespace OpenHardwareMonitor.Contracts {

  /// <summary>
  /// Version of the sensor schema carried by every snapshot. Additive changes bump the
  /// minor part; any breaking change bumps the major part and requires sign-off from
  /// all tracks, because this schema is the only shared surface between them.
  /// </summary>
  public static class SensorSchema {
    public const string Version = "1.0";
  }

  /// <summary>One reading of a single sensor at a point in time.</summary>
  public sealed class SensorValueDto {

    public SensorValueDto() {
    }

    public SensorValueDto(float value, DateTime timeUtc) {
      Value = value;
      TimeUtc = timeUtc;
    }

    public float Value { get; set; }

    public DateTime TimeUtc { get; set; }
  }

  /// <summary>
  /// A sensor exposed by a hardware component. Mirrors
  /// <c>OpenHardwareMonitor.Hardware.ISensor</c> without any behaviour.
  /// </summary>
  public sealed class SensorDto {

    /// <summary>Stable identifier, e.g. <c>/intelcpu/0/temperature/0</c>.</summary>
    public string Identifier { get; set; }

    public string Name { get; set; }

    public SensorType SensorType { get; set; }

    public int Index { get; set; }

    public bool IsDefaultHidden { get; set; }

    public string Unit { get; set; }

    public float? Value { get; set; }

    public float? Min { get; set; }

    public float? Max { get; set; }

    public IList<SensorValueDto> History { get; set; } = new List<SensorValueDto>();

    public IList<ParameterDto> Parameters { get; set; } = new List<ParameterDto>();
  }

  /// <summary>A configurable parameter of a sensor.</summary>
  public sealed class ParameterDto {

    public string Identifier { get; set; }

    public string Name { get; set; }

    public string Description { get; set; }

    public float Value { get; set; }

    public float DefaultValue { get; set; }

    public bool IsDefault { get; set; }
  }

  /// <summary>A hardware component and its sensors, possibly nested.</summary>
  public sealed class HardwareDto {

    public string Identifier { get; set; }

    public string Name { get; set; }

    /// <summary>Name of <c>OpenHardwareMonitor.Hardware.HardwareType</c>, e.g. <c>CPU</c>.</summary>
    public string HardwareType { get; set; }

    public IList<SensorDto> Sensors { get; set; } = new List<SensorDto>();

    public IList<HardwareDto> SubHardware { get; set; } = new List<HardwareDto>();
  }

  /// <summary>
  /// Complete snapshot of one machine at one instant: the unit of exchange between the
  /// host, the API, the messaging producers and the observability exporters.
  /// </summary>
  public sealed class ComputerSnapshotDto {

    public string SchemaVersion { get; set; } = SensorSchema.Version;

    public string MachineName { get; set; }

    public DateTime TimestampUtc { get; set; }

    public IList<HardwareDto> Hardware { get; set; } = new List<HardwareDto>();
  }
}
