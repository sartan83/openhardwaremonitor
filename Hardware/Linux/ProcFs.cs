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

  /// <summary>One cumulative CPU time sample as reported by a /proc/stat cpu line.</summary>
  internal struct CpuTimes {

    public string Name;
    public ulong Idle;
    public ulong Total;

    public float LoadSince(CpuTimes previous) {
      ulong total = Total - previous.Total;
      if (total == 0)
        return 0;

      ulong busy = total - (Idle - previous.Idle);
      return Math.Min(100f, 100f * busy / total);
    }
  }

  /// <summary>Parsers for the Linux pseudo file systems the Linux groups read.</summary>
  internal static class ProcFs {

    public static IReadOnlyList<CpuTimes> ParseStat(string content) {
      List<CpuTimes> result = new List<CpuTimes>();

      foreach (string line in SplitLines(content)) {
        if (!line.StartsWith("cpu", StringComparison.Ordinal))
          continue;

        string[] fields = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 5)
          continue;

        CpuTimes times = new CpuTimes { Name = fields[0] };
        for (int i = 1; i < fields.Length; i++) {
          if (!ulong.TryParse(fields[i], NumberStyles.Integer,
            CultureInfo.InvariantCulture, out ulong value))
            continue;

          // guest (field 9) and guest_nice (field 10) are already part of user and nice,
          // so counting them again would overstate the load of virtualized hosts
          if (i == 9 || i == 10)
            continue;

          times.Total += value;
          // idle (field 4) and iowait (field 5) both count as not busy
          if (i == 4 || i == 5)
            times.Idle += value;
        }

        result.Add(times);
      }

      return result;
    }

    /// <summary>Returns the /proc/meminfo entries converted from kB to bytes.</summary>
    public static IDictionary<string, ulong> ParseMemInfo(string content) {
      Dictionary<string, ulong> result = new Dictionary<string, ulong>();

      foreach (string line in SplitLines(content)) {
        int colon = line.IndexOf(':');
        if (colon <= 0)
          continue;

        string key = line.Substring(0, colon);
        string[] fields = line.Substring(colon + 1)
          .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length == 0)
          continue;

        if (!ulong.TryParse(fields[0], NumberStyles.Integer,
          CultureInfo.InvariantCulture, out ulong value))
          continue;

        if (fields.Length > 1 && fields[1] == "kB")
          value *= 1024;

        result[key] = value;
      }

      return result;
    }

    /// <summary>Returns the per-core "cpu MHz" values of /proc/cpuinfo.</summary>
    public static IReadOnlyList<float> ParseCpuMHz(string content) {
      List<float> result = new List<float>();

      foreach (string line in SplitLines(content)) {
        if (!line.StartsWith("cpu MHz", StringComparison.Ordinal))
          continue;

        int colon = line.IndexOf(':');
        if (colon < 0)
          continue;

        if (float.TryParse(line.Substring(colon + 1).Trim(),
          NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
          result.Add(value);
      }

      return result;
    }

    /// <summary>Returns the model name of /proc/cpuinfo, or null.</summary>
    public static string ParseCpuModel(string content) {
      foreach (string line in SplitLines(content)) {
        if (!line.StartsWith("model name", StringComparison.Ordinal))
          continue;

        int colon = line.IndexOf(':');
        if (colon >= 0)
          return line.Substring(colon + 1).Trim();
      }

      return null;
    }

    public static string TryReadFile(string path) {
      try {
        return File.ReadAllText(path);
      } catch (IOException) {
        return null;
      } catch (UnauthorizedAccessException) {
        return null;
      }
    }

    public static float? TryReadValue(string path, float scale) {
      string content = TryReadFile(path);
      if (content == null)
        return null;

      if (!float.TryParse(content.Trim(), NumberStyles.Float,
        CultureInfo.InvariantCulture, out float value))
        return null;

      return value / scale;
    }

    private static IEnumerable<string> SplitLines(string content) {
      if (string.IsNullOrEmpty(content))
        yield break;

      using (StringReader reader = new StringReader(content)) {
        string line;
        while ((line = reader.ReadLine()) != null)
          yield return line;
      }
    }
  }
}
