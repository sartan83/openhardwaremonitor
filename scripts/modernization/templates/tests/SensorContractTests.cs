using System;
using System.Linq;
using OpenHardwareMonitor.Contracts;
using Xunit;

namespace OpenHardwareMonitor.Contracts.Tests;

/// <summary>
/// Guards the shared schema: these tests fail if a track changes the frozen contract
/// without going through the cross-track review described in the project README.
/// </summary>
public class SensorContractTests {

  private static readonly (string Name, int Value)[] FrozenSensorTypes = {
    ("Voltage", 0),
    ("Clock", 1),
    ("Temperature", 2),
    ("Load", 3),
    ("Fan", 4),
    ("Flow", 5),
    ("Control", 6),
    ("Level", 7),
    ("Factor", 8),
    ("Power", 9),
    ("Data", 10),
    ("SmallData", 11),
    ("Throughput", 12),
  };

  [Fact]
  public void SensorType_values_are_frozen() {
    var actual = Enum.GetValues<SensorType>()
      .Select(v => (Name: v.ToString(), Value: (int)v))
      .OrderBy(v => v.Value)
      .ToArray();

    Assert.Equal(FrozenSensorTypes, actual);
  }

  [Fact]
  public void Every_sensor_type_has_a_unit() {
    foreach (var sensorType in Enum.GetValues<SensorType>())
      Assert.False(string.IsNullOrEmpty(SensorUnits.ForSensorType(sensorType)));
  }

  [Fact]
  public void Snapshots_default_to_the_current_schema_version() {
    Assert.Equal(SensorSchema.Version, new ComputerSnapshotDto().SchemaVersion);
  }
}
