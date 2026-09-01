using System;
using Xunit;

namespace OpenHardwareMonitor.Linux.Tests;

/// <summary>
/// A fact that only runs where the sysfs/procfs sensor path exists; on the Windows CI
/// leg the same code path is covered by the WinRing0 groups instead.
/// </summary>
public sealed class LinuxOnlyFactAttribute : FactAttribute {

  public LinuxOnlyFactAttribute() {
    if (!OperatingSystem.IsLinux())
      Skip = "requires Linux (/proc and /sys/class/hwmon)";
  }
}
