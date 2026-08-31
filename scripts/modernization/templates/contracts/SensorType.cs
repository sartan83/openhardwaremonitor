namespace OpenHardwareMonitor.Contracts {

  /// <summary>
  /// Frozen copy of <c>OpenHardwareMonitor.Hardware.SensorType</c>.
  /// The numeric values are part of the wire format and must never be reordered or
  /// reused; new sensor types are appended with the next free value.
  /// </summary>
  public enum SensorType {
    Voltage = 0, // V
    Clock = 1, // MHz
    Temperature = 2, // °C
    Load = 3, // %
    Fan = 4, // RPM
    Flow = 5, // L/h
    Control = 6, // %
    Level = 7, // %
    Factor = 8, // 1
    Power = 9, // W
    Data = 10, // GB = 2^30 bytes
    SmallData = 11, // MB = 2^20 bytes
    Throughput = 12, // MB/s = 2^20 bytes/s
  }

  /// <summary>
  /// Canonical unit string for every <see cref="SensorType"/>.
  /// </summary>
  public static class SensorUnits {

    public static string ForSensorType(SensorType sensorType) {
      switch (sensorType) {
        case SensorType.Voltage: return "V";
        case SensorType.Clock: return "MHz";
        case SensorType.Temperature: return "°C";
        case SensorType.Load: return "%";
        case SensorType.Fan: return "RPM";
        case SensorType.Flow: return "L/h";
        case SensorType.Control: return "%";
        case SensorType.Level: return "%";
        case SensorType.Factor: return "1";
        case SensorType.Power: return "W";
        case SensorType.Data: return "GB";
        case SensorType.SmallData: return "MB";
        case SensorType.Throughput: return "MB/s";
        default: return string.Empty;
      }
    }
  }
}
