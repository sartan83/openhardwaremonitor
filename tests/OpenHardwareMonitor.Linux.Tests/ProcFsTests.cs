using System.Collections.Generic;
using OpenHardwareMonitor.Hardware.Linux;
using Xunit;

namespace OpenHardwareMonitor.Linux.Tests;

public class ProcFsTests {

  private const string Stat =
    "cpu  100 0 100 800 0 0 0 0 0 0\n" +
    "cpu0 50 0 50 400 0 0 0 0 0 0\n" +
    "cpu1 50 0 50 400 0 0 0 0 0 0\n" +
    "intr 12345\n" +
    "ctxt 678\n";

  [Fact]
  public void ParseStatReadsTheAggregateAndEveryCore() {
    IReadOnlyList<CpuTimes> times = ProcFs.ParseStat(Stat);

    Assert.Equal(3, times.Count);
    Assert.Equal("cpu", times[0].Name);
    Assert.Equal(1000ul, times[0].Total);
    Assert.Equal(800ul, times[0].Idle);
  }

  [Fact]
  public void LoadIsTheBusyFractionBetweenTwoSamples() {
    CpuTimes previous = ProcFs.ParseStat(Stat)[0];
    CpuTimes current = ProcFs.ParseStat(
      "cpu  200 0 200 1600 0 0 0 0 0 0\n")[0];

    Assert.Equal(20f, current.LoadSince(previous), 3);
  }

  [Fact]
  public void LoadIsZeroWhenNoTimePassed() {
    CpuTimes sample = ProcFs.ParseStat(Stat)[0];

    Assert.Equal(0f, sample.LoadSince(sample));
  }

  [Fact]
  public void IoWaitCountsAsIdle() {
    CpuTimes previous = ProcFs.ParseStat("cpu 0 0 0 0 0 0 0 0 0 0\n")[0];
    CpuTimes current = ProcFs.ParseStat("cpu 0 0 0 50 50 0 0 0 0 0\n")[0];

    Assert.Equal(0f, current.LoadSince(previous));
  }

  [Fact]
  public void GuestTimeIsNotCountedTwice() {
    // fields: user nice system idle iowait irq softirq steal guest guest_nice
    // the 100 guest ticks are already part of the 100 user ticks
    CpuTimes times = ProcFs.ParseStat("cpu 100 20 100 800 0 0 0 0 100 20\n")[0];

    Assert.Equal(1020ul, times.Total);
    Assert.Equal(800ul, times.Idle);
  }

  [Fact]
  public void ParseMemInfoConvertsKilobytesToBytes() {
    IDictionary<string, ulong> memInfo = ProcFs.ParseMemInfo(
      "MemTotal:       16316476 kB\n" +
      "MemFree:          201736 kB\n" +
      "MemAvailable:    8000000 kB\n" +
      "HugePages_Total:       0\n");

    Assert.Equal(16316476ul * 1024, memInfo["MemTotal"]);
    Assert.Equal(8000000ul * 1024, memInfo["MemAvailable"]);
    Assert.Equal(0ul, memInfo["HugePages_Total"]);
  }

  [Fact]
  public void ParseCpuMHzReturnsOneEntryPerCore() {
    IReadOnlyList<float> clocks = ProcFs.ParseCpuMHz(
      "processor\t: 0\ncpu MHz\t\t: 2800.000\n" +
      "processor\t: 1\ncpu MHz\t\t: 3200.125\n");

    Assert.Equal(new[] { 2800f, 3200.125f }, clocks);
  }

  [Fact]
  public void ParseCpuModelReadsTheModelName() {
    Assert.Equal("Intel(R) Xeon(R) Platinum",
      ProcFs.ParseCpuModel("vendor_id\t: GenuineIntel\n" +
        "model name\t: Intel(R) Xeon(R) Platinum\n"));
    Assert.Null(ProcFs.ParseCpuModel("vendor_id\t: GenuineIntel\n"));
  }

  [Fact]
  public void MissingFilesDoNotThrow() {
    Assert.Null(ProcFs.TryReadFile("/proc/definitely-not-here"));
    Assert.Null(ProcFs.TryReadValue("/proc/definitely-not-here", 1000f));
    Assert.Empty(ProcFs.ParseStat(null!));
  }
}
