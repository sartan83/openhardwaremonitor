/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace OpenHardwareMonitor.Hardware.Linux {

  /// <summary>One sysfs sensor input file of an hwmon device.</summary>
  internal sealed class HwmonInput {

    public HwmonInput(string path, string label, SensorType sensorType,
      int index, float scale) {
      Path = path;
      Label = label;
      SensorType = sensorType;
      Index = index;
      Scale = scale;
    }

    public string Path { get; private set; }

    public string Label { get; private set; }

    public SensorType SensorType { get; private set; }

    public int Index { get; private set; }

    /// <summary>Divisor converting the raw sysfs value into the sensor's unit.</summary>
    public float Scale { get; private set; }

    public float? Read() {
      return ProcFs.TryReadValue(Path, Scale);
    }
  }

  /// <summary>An /sys/class/hwmon/hwmonN device and the inputs it exposes.</summary>
  internal sealed class HwmonDevice {

    private static readonly string[] prefixes = { "temp", "fan", "in", "power", "curr" };

    private HwmonDevice(string path, string name, string key,
      IList<HwmonInput> inputs) {
      Path = path;
      Name = name;
      Key = key;
      Inputs = inputs;
    }

    public string Path { get; private set; }

    public string Name { get; private set; }

    /// <summary>
    /// Identity derived from the driver name and the bus address behind the hwmon link,
    /// which stays the same when unrelated devices change the hwmonN numbering.
    /// </summary>
    public string Key { get; private set; }

    public IList<HwmonInput> Inputs { get; private set; }

    public static IEnumerable<HwmonDevice> Enumerate(string root) {
      if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
        yield break;

      string[] devices;
      try {
        devices = Directory.GetDirectories(root);
      } catch (IOException) {
        yield break;
      } catch (UnauthorizedAccessException) {
        yield break;
      }

      Array.Sort(devices, StringComparer.Ordinal);

      foreach (string device in devices) {
        HwmonDevice parsed = TryRead(device);
        if (parsed != null && parsed.Inputs.Count > 0)
          yield return parsed;
      }
    }

    private static HwmonDevice TryRead(string path) {
      string name = ProcFs.TryReadFile(System.IO.Path.Combine(path, "name"));
      name = name == null ? System.IO.Path.GetFileName(path) : name.Trim();

      string[] files;
      try {
        files = Directory.GetFiles(path);
      } catch (IOException) {
        return null;
      } catch (UnauthorizedAccessException) {
        return null;
      }

      Array.Sort(files, StringComparer.Ordinal);

      List<HwmonInput> inputs = new List<HwmonInput>();
      foreach (string file in files) {
        string fileName = System.IO.Path.GetFileName(file);
        if (!fileName.EndsWith("_input", StringComparison.Ordinal))
          continue;

        string key = fileName.Substring(0, fileName.Length - "_input".Length);
        string prefix = null;
        foreach (string candidate in prefixes) {
          if (key.StartsWith(candidate, StringComparison.Ordinal) &&
            int.TryParse(key.Substring(candidate.Length), NumberStyles.Integer,
              CultureInfo.InvariantCulture, out int _)) {
            prefix = candidate;
            break;
          }
        }

        if (prefix == null)
          continue;

        if (!int.TryParse(key.Substring(prefix.Length), NumberStyles.Integer,
          CultureInfo.InvariantCulture, out int number))
          continue;

        SensorType sensorType;
        float scale;
        switch (prefix) {
          case "temp": sensorType = SensorType.Temperature; scale = 1000f; break;
          case "fan": sensorType = SensorType.Fan; scale = 1f; break;
          case "in": sensorType = SensorType.Voltage; scale = 1000f; break;
          case "power": sensorType = SensorType.Power; scale = 1000000f; break;
          default: sensorType = SensorType.Level; scale = 1000f; break;
        }

        if (prefix == "curr")
          continue;

        string label = ProcFs.TryReadFile(
          System.IO.Path.Combine(path, key + "_label"));
        label = string.IsNullOrEmpty(label)
          ? DefaultLabel(prefix, number)
          : label.Trim();

        inputs.Add(new HwmonInput(file, label, sensorType, number - 1, scale));
      }

      return new HwmonDevice(path, name, BuildKey(path, name), inputs);
    }

    private static string BuildKey(string path, string name) {
      string device = null;
#if !NET48
      try {
        // /sys/class/hwmon/hwmonN/device points at the bus address, e.g. platform/nct6775.656
        string link = System.IO.Path.Combine(path, "device");
        FileSystemInfo target = Directory.Exists(link)
          ? new DirectoryInfo(link).ResolveLinkTarget(true)
          : null;
        if (target != null)
          device = System.IO.Path.GetFileName(target.FullName);
      } catch (IOException) {
      } catch (UnauthorizedAccessException) {
      }
#endif

      if (string.IsNullOrEmpty(device))
        device = System.IO.Path.GetFileName(path);

      return Sanitize(name) + "-" + Sanitize(device);
    }

    /// <summary>Identifiers may not contain spaces or separators.</summary>
    private static string Sanitize(string value) {
      char[] characters = value.ToCharArray();
      for (int i = 0; i < characters.Length; i++) {
        if (!char.IsLetterOrDigit(characters[i]) && characters[i] != '.')
          characters[i] = '_';
      }
      return new string(characters);
    }

    private static string DefaultLabel(string prefix, int number) {
      switch (prefix) {
        case "temp": return "Temperature #" + number;
        case "fan": return "Fan #" + number;
        case "in": return "Voltage #" + number;
        case "power": return "Power #" + number;
        default: return prefix + number;
      }
    }
  }
}
