# Track D — web API + SPA

Branch: `track/web-api`

## Owns (only this track edits these paths)

- `src/OpenHardwareMonitor.Api/**` (this project)
- `Utilities/HttpServer.cs`
- `Resources/Web/**`

Read-only for this track: `Hardware/**`, `GUI/**`, `src/OpenHardwareMonitor.Contracts`.

## What is here

An ASP.NET Core minimal-API skeleton with the endpoints the current embedded server
exposes, plus Swagger:

- `GET /api/v1/snapshot` — full `ComputerSnapshotDto`.
- `GET /api/v1/sensors` — flattened sensor list.
- `GET /healthz`.

## TODO

1. Replace `Utilities/HttpServer.cs` (`HttpListener`, which throws
   `PlatformNotSupportedException` off Windows) with this project; keep the legacy
   `/data.json` shape behind `/api/legacy/data.json` until the desktop UI stops using it.
2. Serve a modern SPA in place of `Resources/Web/**` (jQuery 1.7 / Knockout 2.1 /
   jquery.treeTable): build it into `wwwroot`, keep the embedded resources until the
   swap is complete.
3. Feed `ISnapshotProvider` from the Track C host — in-process sink first, then a
   subscription to the Track E broker for the out-of-process deployment.
4. Add authentication/authorization and CORS; the legacy server had none.
5. Keep the response schema exactly `src/OpenHardwareMonitor.Contracts`; schema changes
   are cross-track PRs.
