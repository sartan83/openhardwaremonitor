using System;
using System.IO;
using System.Linq;
using OpenHardwareMonitor.Contracts;
using OpenHardwareMonitor.Hardware.Linux;
using OpenHardwareMonitor.Host;
using Xunit;

namespace OpenHardwareMonitor.Linux.Tests;

public class HwmonTests {

  [Fact]
  public void InputsAreDiscoveredWithLabelsUnitsAndScales() {
    string root = Path.Combine(Path.GetTempPath(), "ohm-hwmon-" + Guid.NewGuid());
    string device = Path.Combine(root, "hwmon0");
    Directory.CreateDirectory(device);

    try {
      File.WriteAllText(Path.Combine(device, "name"), "nct6798\n");
      File.WriteAllText(Path.Combine(device, "temp1_input"), "42500\n");
      File.WriteAllText(Path.Combine(device, "temp1_label"), "CPU Package\n");
      File.WriteAllText(Path.Combine(device, "fan2_input"), "1200\n");
      File.WriteAllText(Path.Combine(device, "in0_input"), "1230\n");
      File.WriteAllText(Path.Combine(device, "power1_input"), "15000000\n");
      File.WriteAllText(Path.Combine(device, "temp1_crit"), "100000\n");

      HwmonDevice parsed = Assert.Single(HwmonDevice.Enumerate(root));

      Assert.Equal("nct6798", parsed.Name);
      Assert.Equal(4, parsed.Inputs.Count);

      HwmonInput temperature = parsed.Inputs.Single(
        input => input.SensorType == OpenHardwareMonitor.Hardware.SensorType.Temperature);
      Assert.Equal("CPU Package", temperature.Label);
      Assert.Equal(42.5f, temperature.Read());

      Assert.Equal(1200f, parsed.Inputs.Single(
        input => input.SensorType == OpenHardwareMonitor.Hardware.SensorType.Fan).Read());
      Assert.Equal("Fan #2", parsed.Inputs.Single(
        input => input.SensorType == OpenHardwareMonitor.Hardware.SensorType.Fan).Label);
      Assert.Equal(1.23f, parsed.Inputs.Single(
        input => input.SensorType == OpenHardwareMonitor.Hardware.SensorType.Voltage).Read());
      Assert.Equal(15f, parsed.Inputs.Single(
        input => input.SensorType == OpenHardwareMonitor.Hardware.SensorType.Power).Read());
    } finally {
      Directory.Delete(root, true);
    }
  }

  [Fact]
  public void KeyFollowsTheDeviceBehindTheHwmonLinkNotItsNumbering() {
    string root = Path.Combine(Path.GetTempPath(), "ohm-hwmon-" + Guid.NewGuid());
    string bus = Path.Combine(root, "bus", "nct6775.656");
    Directory.CreateDirectory(bus);

    try {
      string first = CreateDevice(root, "hwmon0", bus);
      string second = CreateDevice(root, "renumbered", "hwmon3", bus);

      Assert.Equal(
        Assert.Single(HwmonDevice.Enumerate(first)).Key,
        Assert.Single(HwmonDevice.Enumerate(second)).Key);
    } finally {
      Directory.Delete(root, true);
    }
  }

  private static string CreateDevice(string root, string name, string bus) =>
    CreateDevice(root, "class", name, bus);

  private static string CreateDevice(
    string root, string parent, string name, string bus) {
    string classRoot = Path.Combine(root, parent);
    string device = Path.Combine(classRoot, name);
    Directory.CreateDirectory(device);
    File.WriteAllText(Path.Combine(device, "name"), "nct6798\n");
    File.WriteAllText(Path.Combine(device, "temp1_input"), "42500\n");
    Directory.CreateSymbolicLink(Path.Combine(device, "device"), bus);
    return classRoot;
  }

  [Fact]
  public void MissingRootYieldsNoDevices() {
    Assert.Empty(HwmonDevice.Enumerate("/sys/class/definitely-not-here"));
    Assert.Empty(HwmonDevice.Enumerate(null));
  }
}

public class ComputerSnapshotSourceTests {

  [LinuxOnlyFact]
  public void CaptureReportsLiveCpuAndMemorySensors() {
    using ComputerSnapshotSource source = new();
    ComputerSnapshotDto snapshot = source.Capture();

    Assert.Equal(SensorSchema.Version, snapshot.SchemaVersion);
    Assert.Equal(Environment.MachineName, snapshot.MachineName);

    HardwareDto cpu = snapshot.Hardware.Single(node => node.HardwareType == "CPU");
    SensorDto totalLoad = cpu.Sensors.Single(
      sensor => sensor.SensorType == SensorType.Load && sensor.Index == 0);
    Assert.InRange(totalLoad.Value!.Value, 0f, 100f);
    Assert.Equal("%", totalLoad.Unit);

    HardwareDto memory = snapshot.Hardware.Single(node => node.HardwareType == "RAM");
    SensorDto used = memory.Sensors.Single(
      sensor => sensor.SensorType == SensorType.Data && sensor.Name == "Used Memory");
    Assert.True(used.Value > 0f);
    Assert.Equal("GB", used.Unit);
  }

  [LinuxOnlyFact]
  public void EverySensorCarriesTheContractUnit() {
    using ComputerSnapshotSource source = new();

    foreach (HardwareDto hardware in source.Capture().Hardware)
      foreach (SensorDto sensor in hardware.Sensors)
        Assert.Equal(SensorUnits.ForSensorType(sensor.SensorType), sensor.Unit);
  }
}
