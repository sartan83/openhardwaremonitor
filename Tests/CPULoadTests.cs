/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.Reflection;
using OpenHardwareMonitor.Hardware.CPU;
using Xunit;

namespace OpenHardwareMonitor.Tests {

  public class CPULoadTests {

    private static bool GetTimes(out long[] idle, out long[] total) {
      MethodInfo method = typeof(CPULoad).GetMethod("GetTimes",
        BindingFlags.NonPublic | BindingFlags.Static);
      Assert.NotNull(method);

      object[] arguments = new object[] { null, null };
      bool result = (bool)method.Invoke(null, arguments);
      idle = (long[])arguments[0];
      total = (long[])arguments[1];
      return result;
    }

    [Fact]
    public void GetTimes_ReportsOneEntryPerProcessor() {
      if (!OperatingSystem.IsLinux() && !OperatingSystem.IsWindows())
        return;

      long[] idle, total;
      Assert.True(GetTimes(out idle, out total));

      Assert.NotEmpty(idle);
      Assert.Equal(idle.Length, total.Length);
      Assert.True(idle.Length >= Environment.ProcessorCount);

      for (int i = 0; i < idle.Length; i++) {
        Assert.True(idle[i] >= 0);
        Assert.True(total[i] >= idle[i]);
      }
    }

    [Fact]
    public void GetTimes_AccumulatesMonotonically() {
      if (!OperatingSystem.IsLinux() && !OperatingSystem.IsWindows())
        return;

      long[] firstIdle, firstTotal;
      Assert.True(GetTimes(out firstIdle, out firstTotal));

      System.Threading.Thread.Sleep(100);

      long[] secondIdle, secondTotal;
      Assert.True(GetTimes(out secondIdle, out secondTotal));

      Assert.Equal(firstTotal.Length, secondTotal.Length);
      for (int i = 0; i < firstTotal.Length; i++) {
        Assert.True(secondIdle[i] >= firstIdle[i]);
        Assert.True(secondTotal[i] >= firstTotal[i]);
      }
    }
  }
}
