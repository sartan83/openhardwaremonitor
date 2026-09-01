using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenHardwareMonitor.Host;

IHost host = Host.CreateDefaultBuilder(args)
  .ConfigureServices((context, services) => {
    services.AddSensorPolling(context.Configuration);
    services.AddSingleton<ISnapshotSink, ConsoleSnapshotSink>();
  })
  .Build();

await host.RunAsync();
