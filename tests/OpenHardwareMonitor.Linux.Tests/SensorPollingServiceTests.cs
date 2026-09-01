using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpenHardwareMonitor.Contracts;
using OpenHardwareMonitor.Host;
using Xunit;

namespace OpenHardwareMonitor.Linux.Tests;

public class SensorPollingOptionsTests {

  [Theory]
  [InlineData(0)]
  [InlineData(-5)]
  public void NonPositiveIntervalsFallBackToTheDefault(int seconds) {
    SensorPollingOptions options = new() { Interval = TimeSpan.FromSeconds(seconds) };

    Assert.Equal(SensorPollingOptions.Default, options.EffectiveInterval);
  }

  [Fact]
  public void PositiveIntervalsAreKept() {
    SensorPollingOptions options = new() { Interval = TimeSpan.FromMilliseconds(250) };

    Assert.Equal(TimeSpan.FromMilliseconds(250), options.EffectiveInterval);
  }
}

public class SensorPollingServiceTests {

  private sealed class FailingSource : ISensorSnapshotSource {

    private int captures;

    public int Captures => captures;

    public ComputerSnapshotDto Capture() {
      if (Interlocked.Increment(ref captures) == 1)
        throw new InvalidOperationException("transient sysfs failure");

      return new ComputerSnapshotDto();
    }
  }

  private sealed class CountingSink : ISnapshotSink {

    private int published;

    public int Published => published;

    public Task PublishAsync(ComputerSnapshotDto snapshot, CancellationToken cancellationToken) {
      Interlocked.Increment(ref published);
      return Task.CompletedTask;
    }
  }

  [Fact]
  public async Task ACaptureFailureIsLoggedAndTheLoopKeepsPolling() {
    FailingSource source = new();
    CountingSink sink = new();
    SensorPollingService service = new(
      source,
      new List<ISnapshotSink> { sink },
      new OptionsMonitorStub(new SensorPollingOptions {
        Interval = TimeSpan.FromMilliseconds(10),
      }),
      NullLogger<SensorPollingService>.Instance);

    using CancellationTokenSource cancellation = new();
    await service.StartAsync(cancellation.Token);

    for (int i = 0; i < 100 && sink.Published == 0; i++)
      await Task.Delay(20, cancellation.Token);

    await service.StopAsync(CancellationToken.None);

    Assert.True(source.Captures > 1);
    Assert.True(sink.Published > 0);
  }

  private sealed class OptionsMonitorStub : IOptionsMonitor<SensorPollingOptions> {

    public OptionsMonitorStub(SensorPollingOptions value) => CurrentValue = value;

    public SensorPollingOptions CurrentValue { get; }

    public SensorPollingOptions Get(string? name) => CurrentValue;

    public IDisposable? OnChange(Action<SensorPollingOptions, string?> listener) => null;
  }
}
