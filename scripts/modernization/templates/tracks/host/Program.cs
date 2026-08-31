using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenHardwareMonitor.Host;

IHost host = Host.CreateDefaultBuilder(args)
  .ConfigureServices((context, services) => {
    services.Configure<SensorPollingOptions>(context.Configuration.GetSection("SensorPolling"));
    services.AddSingleton<ISensorSnapshotSource, StubSensorSnapshotSource>();
    services.AddSingleton<ISnapshotSink, ConsoleSnapshotSink>();
    services.AddHostedService<SensorPollingService>();
  })
  .Build();

await host.RunAsync();
