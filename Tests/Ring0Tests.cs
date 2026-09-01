/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Reflection;
using System.Runtime.InteropServices;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.Tests {

  public class Ring0Tests {

    [Theory]
    [InlineData(0, 0, 0, 0x0000u)]
    [InlineData(0, 0, 1, 0x0001u)]
    [InlineData(0, 1, 0, 0x0008u)]
    [InlineData(0, 0x18, 3, 0x00C3u)]
    [InlineData(1, 0, 0, 0x0100u)]
    [InlineData(0xFF, 0x1F, 7, 0xFFFFu)]
    public void GetPciAddress_PacksBusDeviceFunction(byte bus, byte device,
      byte function, uint expected)
    {
      Assert.Equal(expected, Ring0.GetPciAddress(bus, device, function));
    }

    [Theory]
    [InlineData(0x20)] // only the lower five bits of the device are used
    [InlineData(0x3F)]
    public void GetPciAddress_MasksDeviceOverflow(byte device) {
      Assert.Equal(Ring0.GetPciAddress(0, (byte)(device & 0x1F), 0),
        Ring0.GetPciAddress(0, device, 0));
    }

    [Fact]
    public void GetPciAddress_MasksFunctionOverflow() {
      Assert.Equal(Ring0.GetPciAddress(0, 0, 1), Ring0.GetPciAddress(0, 0, 9));
    }

    [Theory]
    // The WinRing0 driver reads these structures verbatim from the ioctl
    // input buffer, so their size and packing must not change.
    [InlineData("WrmsrInput", 12)]
    [InlineData("WriteIoPortInput", 5)]
    [InlineData("ReadPciConfigInput", 8)]
    [InlineData("WritePciConfigInput", 12)]
    [InlineData("ReadMemoryInput", 16)]
    public void DriverInputStructs_HaveStableLayout(string name, int size) {
      Type type = typeof(Ring0).GetNestedType(name,
        BindingFlags.NonPublic | BindingFlags.Public);
      Assert.NotNull(type);

      StructLayoutAttribute layout = type.StructLayoutAttribute;
      Assert.NotNull(layout);
      Assert.Equal(LayoutKind.Sequential, layout.Value);
      Assert.Equal(1, layout.Pack);
      Assert.Equal(size, Marshal.SizeOf(type));
    }

    [Fact]
    public void MsrAndPciAccess_DegradeGracefullyWithoutDriver() {
      // Without an open driver (Linux without root, or Windows without
      // WinRing0) all low level accesses must fail instead of throwing.
      if (Ring0.IsOpen)
        return;

      uint eax, edx, value;
      Assert.False(Ring0.Rdmsr(0x10, out eax, out edx));
      Assert.False(Ring0.Wrmsr(0x10, 0, 0));
      Assert.False(Ring0.ReadPciConfig(0, 0, out value));
      Assert.False(Ring0.WritePciConfig(0, 0, 0));
      Assert.Equal(0u, eax);
      Assert.Equal(0u, edx);
      Assert.Equal(0u, value);
    }
  }
}
