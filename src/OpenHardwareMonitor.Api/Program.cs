using System.Text.Json.Serialization;
using OpenHardwareMonitor.Api;
using OpenHardwareMonitor.Contracts;
using OpenHardwareMonitor.Host;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
  options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.Configure<ApiAccessOptions>(
  builder.Configuration.GetSection(ApiAccessOptions.SectionName));
builder.Services.AddSingleton<ApiAccessFilter>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.SchemaFilter<EnumNameSchemaFilter>());

// the polling loop runs in this process, so the HTTP layer serves live sensor data
builder.Services.AddSensorPolling(builder.Configuration);
builder.Services.AddSingleton<ISnapshotProvider, HostSnapshotProvider>();

WebApplication app = builder.Build();

// the schema browser is a development aid, not part of the deployed surface
if (app.Environment.IsDevelopment()) {
  app.UseSwagger();
  app.UseSwaggerUI();
} else {
  app.UseHsts();
  app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/v1/snapshot", (ISnapshotProvider provider) => provider.Current())
  .AddEndpointFilter<ApiAccessFilter>()
  .WithName("GetSnapshot")
  .WithOpenApi();

app.MapGet("/api/v1/sensors", (ISnapshotProvider provider) => provider.Current().Flatten())
  .AddEndpointFilter<ApiAccessFilter>()
  .WithName("GetSensors")
  .WithOpenApi();

// liveness only: the schema version travels with the (protected) snapshots
app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));

app.Run();
