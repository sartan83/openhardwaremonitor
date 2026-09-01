/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.Collections.Generic;
using System.Text;

namespace OpenHardwareMonitor.Hardware.Linux {

  internal abstract class LinuxGroup : IGroup {

    protected readonly List<Hardware> hardware = new List<Hardware>();

    public IHardware[] Hardware {
      get { return hardware.ToArray(); }
    }

    public string GetReport() {
      StringBuilder report = new StringBuilder();
      foreach (Hardware item in hardware)
        report.Append(item.GetReport());
      return report.ToString();
    }

    public void Close() {
      foreach (Hardware item in hardware)
        item.Close();
    }
  }

  internal sealed class LinuxCpuGroup : LinuxGroup {

    public LinuxCpuGroup(ISettings settings) {
      hardware.Add(new LinuxCpu(settings));
    }
  }

  internal sealed class LinuxMemoryGroup : LinuxGroup {

    public LinuxMemoryGroup(ISettings settings) {
      hardware.Add(new LinuxMemory(settings));
    }
  }

  internal sealed class LinuxHwmonGroup : LinuxGroup {

    private static readonly string[] cpuHwmonNames =
      { "coretemp", "k10temp", "zenpower", "cpu_thermal" };

    public LinuxHwmonGroup(ISettings settings) {
      int index = 0;
      foreach (HwmonDevice device in HwmonDevice.Enumerate(
        DriverPaths.Current.HardwareMonitorRoot)) {
        // CPU packages are reported by LinuxCpu, do not duplicate them here
        if (Array.IndexOf(cpuHwmonNames, device.Name) >= 0)
          continue;

        hardware.Add(new LinuxHwmonHardware(device, index++, settings));
      }
    }
  }
}
