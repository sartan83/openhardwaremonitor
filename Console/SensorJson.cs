/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System.Collections.Generic;
using System.Text;
using OpenHardwareMonitor.Hardware;

namespace OpenHardwareMonitor.Console {

  /// <summary>
  /// Serializes the sensor tree of a computer into the JSON format that the
  /// Open Hardware Monitor remote web interface consumes (/data.json).
  /// </summary>
  internal static class SensorJson {

    public static string Generate(IComputer computer, string rootName) {
      StringBuilder builder = new StringBuilder();
      int id = 0;
      WriteNode(builder, rootName, string.Empty, string.Empty, string.Empty,
        string.Empty, ref id, delegate(StringBuilder children, ref int nodeId) {
          foreach (IHardware hardware in computer.Hardware)
            WriteHardware(children, hardware, ref nodeId);
        });
      return builder.ToString().TrimEnd(' ', ',');
    }

    private delegate void ChildWriter(StringBuilder builder, ref int id);

    private static void WriteHardware(StringBuilder builder,
      IHardware hardware, ref int id)
    {
      WriteNode(builder, hardware.Name, string.Empty, string.Empty,
        string.Empty, hardware.HardwareType.ToString(), ref id,
        delegate(StringBuilder children, ref int nodeId) {
          foreach (IHardware subHardware in hardware.SubHardware)
            WriteHardware(children, subHardware, ref nodeId);

          foreach (KeyValuePair<SensorType, List<ISensor>> group
            in GroupSensors(hardware))
          {
            SensorType type = group.Key;
            WriteNode(children, type.ToString(), string.Empty, string.Empty,
              string.Empty, type.ToString(), ref nodeId,
              delegate(StringBuilder sensors, ref int sensorId) {
                foreach (ISensor sensor in group.Value) {
                  WriteNode(sensors, sensor.Name,
                    SensorFormat.Format(sensor.SensorType, sensor.Min),
                    SensorFormat.Format(sensor.SensorType, sensor.Value),
                    SensorFormat.Format(sensor.SensorType, sensor.Max),
                    sensor.SensorType.ToString(), ref sensorId, null);
                }
              });
          }
        });
    }

    private static SortedDictionary<SensorType, List<ISensor>> GroupSensors(
      IHardware hardware)
    {
      SortedDictionary<SensorType, List<ISensor>> groups =
        new SortedDictionary<SensorType, List<ISensor>>();

      foreach (ISensor sensor in hardware.Sensors) {
        List<ISensor> list;
        if (!groups.TryGetValue(sensor.SensorType, out list)) {
          list = new List<ISensor>();
          groups.Add(sensor.SensorType, list);
        }
        list.Add(sensor);
      }

      foreach (List<ISensor> list in groups.Values)
        list.Sort(delegate(ISensor a, ISensor b) {
          return a.Index.CompareTo(b.Index);
        });

      return groups;
    }

    private static void WriteNode(StringBuilder builder, string text,
      string min, string value, string max, string type, ref int id,
      ChildWriter childWriter)
    {
      int nodeId = id++;

      builder.Append("{\"id\": ");
      builder.Append(nodeId);
      builder.Append(", \"Text\": \"");
      builder.Append(Escape(text));
      builder.Append("\", \"Children\": [");

      if (childWriter != null) {
        int childrenStart = builder.Length;
        childWriter(builder, ref id);
        if (builder.Length > childrenStart) {
          // remove the trailing separator of the last child
          builder.Length = builder.Length - 2;
        }
      }

      builder.Append("], \"Min\": \"");
      builder.Append(Escape(min));
      builder.Append("\", \"Value\": \"");
      builder.Append(Escape(value));
      builder.Append("\", \"Max\": \"");
      builder.Append(Escape(max));
      builder.Append("\", \"Type\": \"");
      builder.Append(Escape(type));
      builder.Append("\"}, ");
    }

    private static string Escape(string text) {
      if (string.IsNullOrEmpty(text))
        return string.Empty;
      return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
  }
}
