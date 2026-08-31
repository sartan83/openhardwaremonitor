using OpenHardwareMonitor.Api;
using OpenHardwareMonitor.Contracts;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<ISnapshotProvider, StubSnapshotProvider>();

WebApplication app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// TODO(Track D): serve the SPA that replaces Resources/Web/** (jQuery + Knockout).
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
