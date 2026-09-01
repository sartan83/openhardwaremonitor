/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System.Globalization;
using OpenHardwareMonitor.Hardware;

namespace OpenHardwareMonitor.Console {

  /// <summary>
  /// Formats sensor values the same way the Windows GUI does.
  /// </summary>
  internal static class SensorFormat {

    public static string Format(SensorType type, float? value) {
      if (!value.HasValue)
        return "-";

      switch (type) {
        case SensorType.Voltage:
          return Format("{0:F3} V", value.Value);
        case SensorType.Clock:
          return Format("{0:F0} MHz", value.Value);
        case SensorType.Load:
        case SensorType.Control:
        case SensorType.Level:
          return Format("{0:F1} %", value.Value);
        case SensorType.Temperature:
          return Format("{0:F1} \u00B0C", value.Value);
        case SensorType.Fan:
          return Format("{0:F0} RPM", value.Value);
        case SensorType.Flow:
          return Format("{0:F0} L/h", value.Value);
        case SensorType.Factor:
          return Format("{0:F3}", value.Value);
        case SensorType.Power:
          return Format("{0:F1} W", value.Value);
        case SensorType.Data:
          return Format("{0:F1} GB", value.Value);
        case SensorType.SmallData:
          return Format("{0:F1} MB", value.Value);
        case SensorType.Throughput:
          if (value.Value < 1)
            return Format("{0:F1} KB/s", value.Value * 0x400);
          return Format("{0:F1} MB/s", value.Value);
        default:
          return Format("{0:F1}", value.Value);
      }
    }

    private static string Format(string format, float value) {
      return string.Format(CultureInfo.InvariantCulture, format, value);
    }
  }
}
