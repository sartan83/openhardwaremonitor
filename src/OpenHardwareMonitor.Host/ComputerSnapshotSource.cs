using System;
using System.Collections.Generic;
using OpenHardwareMonitor.Contracts;
using OpenHardwareMonitor.Hardware;

namespace OpenHardwareMonitor.Host;

/// <summary>Settings sink for headless runs: nothing is persisted between runs.</summary>
public sealed class InMemorySettings : ISettings {

  private readonly Dictionary<string, string> values = new();

  public bool Contains(string name) => values.ContainsKey(name);

  public void SetValue(string name, string value) => values[name] = value;

  public string GetValue(string name, string value) =>
    values.TryGetValue(name, out string? stored) ? stored : value;

  public void Remove(string name) => values.Remove(name);
}

/// <summary>Updates every hardware node, replacing the GUI's <c>UpdateVisitor</c>.</summary>
internal sealed class UpdateVisitor : IVisitor {

  public void VisitComputer(IComputer computer) => computer.Traverse(this);

  public void VisitHardware(IHardware hardware) {
    hardware.Update();
    foreach (IHardware subHardware in hardware.SubHardware)
      subHardware.Accept(this);
  }

  public void VisitSensor(ISensor sensor) { }

  public void VisitParameter(IParameter parameter) { }
}

/// <summary>
/// Live source: opens a <see cref="Computer"/> once and projects each poll onto the
/// frozen contracts. On Linux the sensors come from sysfs/procfs, on Windows from the
/// existing WinRing0/WMI groups.
/// </summary>
public sealed class ComputerSnapshotSource : ISensorSnapshotSource, IDisposable {

  private readonly Computer computer;
  private readonly UpdateVisitor visitor = new();
  private readonly object gate = new();
  private bool disposed;

  public ComputerSnapshotSource() {
    computer = new Computer(new InMemorySettings()) {
      MainboardEnabled = true,
      CPUEnabled = true,
      RAMEnabled = true,
      GPUEnabled = true,
      HDDEnabled = true,
    };

    computer.Open();
  }

  public ComputerSnapshotDto Capture() {
    lock (gate) {
      if (disposed)
        throw new ObjectDisposedException(nameof(ComputerSnapshotSource));

      computer.Accept(visitor);

      ComputerSnapshotDto snapshot = new() {
        MachineName = Environment.MachineName,
        TimestampUtc = DateTime.UtcNow,
      };

      foreach (IHardware hardware in computer.Hardware)
        snapshot.Hardware.Add(Map(hardware));

      return snapshot;
    }
  }

  public void Dispose() {
    lock (gate) {
      if (disposed)
        return;

      disposed = true;
      computer.Close();
    }
  }

  private static HardwareDto Map(IHardware hardware) {
    HardwareDto dto = new() {
      Identifier = hardware.Identifier.ToString(),
      Name = hardware.Name,
      HardwareType = hardware.HardwareType.ToString(),
    };

    foreach (ISensor sensor in hardware.Sensors)
      dto.Sensors.Add(Map(sensor));

    foreach (IHardware subHardware in hardware.SubHardware)
      dto.SubHardware.Add(Map(subHardware));

    return dto;
  }

  private static SensorDto Map(ISensor sensor) {
    Contracts.SensorType sensorType = (Contracts.SensorType)(int)sensor.SensorType;

    SensorDto dto = new() {
      Identifier = sensor.Identifier.ToString(),
      Name = sensor.Name,
      SensorType = sensorType,
      Index = sensor.Index,
      IsDefaultHidden = sensor.IsDefaultHidden,
      Unit = SensorUnits.ForSensorType(sensorType),
      Value = sensor.Value,
      Min = sensor.Min,
      Max = sensor.Max,
    };

    foreach (SensorValue value in sensor.Values)
      dto.History.Add(new SensorValueDto(value.Value, value.Time));

    foreach (IParameter parameter in sensor.Parameters) {
      dto.Parameters.Add(new ParameterDto {
        Identifier = parameter.Identifier.ToString(),
        Name = parameter.Name,
        Description = parameter.Description,
        Value = parameter.Value,
        DefaultValue = parameter.DefaultValue,
        IsDefault = parameter.IsDefault,
      });
    }

    return dto;
  }
}
