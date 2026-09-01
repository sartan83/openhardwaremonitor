/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System.IO;
using OpenHardwareMonitor.Hardware;

namespace OpenHardwareMonitor.Console {

  /// <summary>
  /// Writes the sensor tree of a computer as indented plain text.
  /// </summary>
  internal static class SensorPrinter {

    public static void Print(IComputer computer, TextWriter writer) {
      foreach (IHardware hardware in computer.Hardware)
        PrintHardware(hardware, writer, 0);
      writer.Flush();
    }

    private static void PrintHardware(IHardware hardware, TextWriter writer,
      int level)
    {
      writer.WriteLine(Indent(level) + hardware.Name +
        " (" + hardware.HardwareType + ")");

      foreach (ISensor sensor in hardware.Sensors) {
        writer.WriteLine(Indent(level + 1) +
          sensor.SensorType + " " + sensor.Name + ": " +
          SensorFormat.Format(sensor.SensorType, sensor.Value) +
          " (min " + SensorFormat.Format(sensor.SensorType, sensor.Min) +
          ", max " + SensorFormat.Format(sensor.SensorType, sensor.Max) + ")");
      }

      foreach (IHardware subHardware in hardware.SubHardware)
        PrintHardware(subHardware, writer, level + 1);
    }

    private static string Indent(int level) {
      return new string(' ', 2 * level);
    }
  }
}
