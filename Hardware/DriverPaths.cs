/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.IO;
using System.Reflection;

namespace OpenHardwareMonitor.Hardware {

  /// <summary>
  /// Platform seam for everything the ring 0 layer needs from the file system: whether a
  /// kernel driver can be installed at all, where its image is written, and where the
  /// kernel already exposes sensors without a driver.
  /// </summary>
  internal interface IDriverPaths {

    /// <summary>True when a kernel driver (WinRing0) can be installed and opened.</summary>
    bool SupportsKernelDriver { get; }

    /// <summary>Root of the kernel's own sensor tree, or null when there is none.</summary>
    string HardwareMonitorRoot { get; }

    /// <summary>Path the driver image is extracted to, or null when unavailable.</summary>
    string GetDriverInstallPath(string extension);
  }

  internal sealed class WindowsDriverPaths : IDriverPaths {

    public bool SupportsKernelDriver {
      get { return true; }
    }

    public string HardwareMonitorRoot {
      get { return null; }
    }

    public string GetDriverInstallPath(string extension) {
      // try to create one next to the assembly first, so the driver survives a reboot
      string location = Assembly.GetExecutingAssembly().Location;
      if (!string.IsNullOrEmpty(location)) {
        try {
          string fileName = Path.ChangeExtension(location, extension);
          using (File.Create(fileName)) {
            return fileName;
          }
        } catch (Exception) { }
      }

      try {
        return Path.GetTempFileName();
      } catch (IOException) {
      } catch (UnauthorizedAccessException) {
      } catch (NotSupportedException) {
      }

      return null;
    }
  }

  /// <summary>
  /// Linux does not need (and cannot load) WinRing0: the kernel publishes the same
  /// counters through sysfs, so the driver install path is intentionally unavailable.
  /// </summary>
  internal sealed class LinuxDriverPaths : IDriverPaths {

    public bool SupportsKernelDriver {
      get { return false; }
    }

    public string HardwareMonitorRoot {
      get { return "/sys/class/hwmon"; }
    }

    public string GetDriverInstallPath(string extension) {
      return null;
    }
  }

  internal static class DriverPaths {

    private static readonly IDriverPaths current = OperatingSystem.IsUnix
      ? (IDriverPaths)new LinuxDriverPaths()
      : new WindowsDriverPaths();

    public static IDriverPaths Current {
      get { return current; }
    }
  }
}
