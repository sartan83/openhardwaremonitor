# Track D — web API + SPA

Branch: `track/web-api`

## Owns (only this track edits these paths)

- `src/OpenHardwareMonitor.Api/**` (this project)
- `Utilities/HttpServer.cs`
- `Resources/Web/**`

Read-only for this track: `Hardware/**`, `GUI/**`, `src/OpenHardwareMonitor.Contracts`.

## What is here

An ASP.NET Core minimal API serving live sensor data: it hosts the Track C polling loop
in-process (`AddSensorPolling`) and reads the latest snapshot from `SnapshotCache`.

- `GET /api/v1/snapshot` — full `ComputerSnapshotDto`.
- `GET /api/v1/sensors` — flattened sensor list.
- `GET /healthz`.
- `/` — a dependency-free dashboard (`wwwroot/index.html`) refreshing once a second.
- `/swagger`.

## TODO

1. Replace `Utilities/HttpServer.cs` (`HttpListener`, which throws
   `PlatformNotSupportedException` off Windows) with this project; keep the legacy
   `/data.json` shape behind `/api/legacy/data.json` until the desktop UI stops using it.
2. Replace the placeholder dashboard in `wwwroot` with the real SPA build; keep the
   `Resources/Web/**` embedded resources until the swap is complete.
3. Add a subscription to the Track E broker so the API can also run out-of-process from
   the host (it currently hosts the polling loop itself).
4. Add authentication/authorization and CORS; the legacy server had none.
5. Keep the response schema exactly `src/OpenHardwareMonitor.Contracts`; schema changes
   are cross-track PRs.

## Running

```bash
ASPNETCORE_URLS=http://localhost:5080 dotnet run --project src/OpenHardwareMonitor.Api
```
