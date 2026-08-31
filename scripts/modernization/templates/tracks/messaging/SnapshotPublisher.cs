using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OpenHardwareMonitor.Contracts;

namespace OpenHardwareMonitor.Messaging;

public sealed class SnapshotTopicOptions {

  /// <summary>Topic/subject snapshots are published to.</summary>
  public string Topic { get; set; } = "openhardwaremonitor.snapshots.v1";

  /// <summary>Partition/routing key; the machine name keeps a host's readings ordered.</summary>
  public string KeyPrefix { get; set; } = "ohm";
}

/// <summary>
/// Push-model replacement for the GUI's <c>timer_Tick</c> pull loop: the Track C host
/// hands every snapshot to a publisher, which forwards it to the broker.
/// </summary>
public interface ISnapshotPublisher {

  Task PublishAsync(ComputerSnapshotDto snapshot, CancellationToken cancellationToken);
}

/// <summary>Serialization shared by every broker implementation.</summary>
public static class SnapshotSerializer {

  private static readonly JsonSerializerOptions Options = new() {
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = false,
  };

  public static byte[] Serialize(ComputerSnapshotDto snapshot) =>
    JsonSerializer.SerializeToUtf8Bytes(snapshot, Options);

  public static ComputerSnapshotDto? Deserialize(ReadOnlySpan<byte> payload) =>
    JsonSerializer.Deserialize<ComputerSnapshotDto>(payload, Options);
}

/// <summary>
/// No-op publisher so the host can run without a broker.
/// TODO(Track E): add KafkaSnapshotPublisher / NatsSnapshotPublisher / MqttSnapshotPublisher.
/// </summary>
public sealed class NullSnapshotPublisher : ISnapshotPublisher {

  public Task PublishAsync(ComputerSnapshotDto snapshot, CancellationToken cancellationToken) =>
    Task.CompletedTask;
}
