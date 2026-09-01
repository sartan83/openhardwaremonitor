/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.Collections.Generic;

namespace OpenHardwareMonitor.Hardware.Linux {

  /// <summary>Memory hardware backed by /proc/meminfo.</summary>
  internal sealed class LinuxMemory : Hardware {

    private const float gigabyte = 1024f * 1024f * 1024f;

    private readonly Sensor load;
    private readonly Sensor used;
    private readonly Sensor available;

    public LinuxMemory(ISettings settings)
      : base("Generic Memory", new Identifier("linuxram", "0"), settings) {
      load = new Sensor("Memory", 0, SensorType.Load, this, settings);
      used = new Sensor("Used Memory", 0, SensorType.Data, this, settings);
      available = new Sensor(
        "Available Memory", 1, SensorType.Data, this, settings);

      Update();
    }

    public override HardwareType HardwareType {
      get { return HardwareType.RAM; }
    }

    public override void Update() {
      IDictionary<string, ulong> memInfo =
        ProcFs.ParseMemInfo(ProcFs.TryReadFile("/proc/meminfo"));

      if (!memInfo.TryGetValue("MemTotal", out ulong total) || total == 0)
        return;

      if (!memInfo.TryGetValue("MemAvailable", out ulong free))
        memInfo.TryGetValue("MemFree", out free);

      ulong usedBytes = total > free ? total - free : 0;

      load.Value = 100f * usedBytes / total;
      used.Value = usedBytes / gigabyte;
      available.Value = free / gigabyte;

      ActivateSensor(load);
      ActivateSensor(used);
      ActivateSensor(available);
    }

    public override string GetReport() {
      return "Linux memory: /proc/meminfo" + Environment.NewLine;
    }
  }
}
