/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using OpenHardwareMonitor.Hardware.CPU;
using Xunit;

namespace OpenHardwareMonitor.Tests {

  public class AMD17CPUTests {

    [Theory]
    // eax, expected multiplier: 2 * (eax & 0xff) / ((eax >> 8) & 0x3f)
    [InlineData(0x00000864u, 25.0)] // FID 0x64, DID 8 -> 2.5 GHz at 100 MHz
    [InlineData(0x00000C60u, 16.0)] // FID 0x60, DID 12
    [InlineData(0x00000108u, 16.0)] // FID 8, DID 1
    [InlineData(0x00004108u, 16.0)] // the bits above the DID are masked off
    [InlineData(0x00003F3Fu, 2.0)] // the maximum FID and DID
    public void GetMultiplier_ComputesFidDidRatio(uint eax, double expected) {
      Assert.Equal(expected, AMD17CPU.GetMultiplier(eax).Value, 6);
    }

    [Theory]
    [InlineData(0x00000000u)] // no MSR data at all
    [InlineData(0x00000064u)] // a valid FID but a zero divisor
    [InlineData(0x0000C000u)] // only bits outside of the DID mask are set
    public void GetMultiplier_ReturnsNullForZeroDivisor(uint eax) {
      // A zero divisor used to produce NaN or Infinity multipliers, which
      // ended up as clock sensor values.
      Assert.Null(AMD17CPU.GetMultiplier(eax));
    }

    [Fact]
    public void GetMultiplier_NeverReturnsNonFiniteValues() {
      for (uint dfsId = 0; dfsId <= 0x3f; dfsId++) {
        for (uint fid = 0; fid <= 0xff; fid += 17) {
          double? multiplier = AMD17CPU.GetMultiplier((dfsId << 8) | fid);
          if (multiplier.HasValue) {
            Assert.False(double.IsNaN(multiplier.Value));
            Assert.False(double.IsInfinity(multiplier.Value));
          }
        }
      }
    }
  }
}
