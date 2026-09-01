/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System.Runtime.InteropServices;
using Xunit;
using OhmOperatingSystem = OpenHardwareMonitor.Hardware.OperatingSystem;

namespace OpenHardwareMonitor.Tests {

  public class OperatingSystemTests {

    [Fact]
    public void PlatformFlags_AreMutuallyExclusive() {
      int platforms =
        (OhmOperatingSystem.IsWindows ? 1 : 0) +
        (OhmOperatingSystem.IsLinux ? 1 : 0) +
        (OhmOperatingSystem.IsMacOS ? 1 : 0);

      Assert.True(platforms <= 1);
    }

    [Fact]
    public void PlatformFlags_MatchRuntimeInformation() {
      Assert.Equal(RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
        OhmOperatingSystem.IsWindows);
      Assert.Equal(RuntimeInformation.IsOSPlatform(OSPlatform.Linux),
        OhmOperatingSystem.IsLinux);
      Assert.Equal(RuntimeInformation.IsOSPlatform(OSPlatform.OSX),
        OhmOperatingSystem.IsMacOS);
    }

    [Fact]
    public void IsUnix_IsTheInverseOfIsWindows() {
      Assert.Equal(!OhmOperatingSystem.IsWindows, OhmOperatingSystem.IsUnix);
    }

    [Fact]
    public void Is64BitOperatingSystem_MatchesTheEnvironment() {
      Assert.Equal(System.Environment.Is64BitOperatingSystem,
        OhmOperatingSystem.Is64BitOperatingSystem);
    }

    [Fact]
    public void PlatformFlags_AreStable() {
      Assert.Equal(OhmOperatingSystem.IsWindows,
        OhmOperatingSystem.IsWindows);
      Assert.Equal(OhmOperatingSystem.IsLinux, OhmOperatingSystem.IsLinux);
    }
  }
}
