/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
  Copyright (C) 2012-2020 Michael Möller <mmoeller@openhardwaremonitor.org>
	
*/

using System;
using System.Runtime.InteropServices;

namespace OpenHardwareMonitor.Hardware {
  public static class OperatingSystem {

    static OperatingSystem() {
      IsWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
      IsLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
      IsMacOS = RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
      IsUnix = !IsWindows;

      Is64BitOperatingSystem = Environment.Is64BitOperatingSystem;
    }

    public static bool IsWindows { get; }

    public static bool IsLinux { get; }

    public static bool IsMacOS { get; }

    /// <summary>
    /// True on every platform that is not Windows.
    /// </summary>
    public static bool IsUnix { get; }

    public static bool Is64BitOperatingSystem { get; }
  }
}
