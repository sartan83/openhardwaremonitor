using System.Text.Json.Serialization;
using OpenHardwareMonitor.Api;
using OpenHardwareMonitor.Contracts;
using OpenHardwareMonitor.Host;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
  options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SchemaFilter<EnumNameSchemaFilter>());

// the polling loop runs in this process, so the HTTP layer serves live sensor data
builder.Services.AddSensorPolling(builder.Configuration);
builder.Services.AddSingleton<ISnapshotProvider, HostSnapshotProvider>();

WebApplication app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/v1/snapshot", (ISnapshotProvider provider) => provider.Current())
  .WithName("GetSnapshot")
  .WithOpenApi();

app.MapGet("/api/v1/sensors", (ISnapshotProvider provider) => provider.Current().Flatten())
  .WithName("GetSensors")
  .WithOpenApi();

app.MapGet("/healthz", () => Results.Ok(new { status = "ok", schema = SensorSchema.Version }));

app.Run();
