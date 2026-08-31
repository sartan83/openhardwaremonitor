# Track C — headless core

Branch: `track/headless-core`

## Owns (only this track edits these paths)

- `src/OpenHardwareMonitor.Host/**` (this project)

Read-only for this track: `Hardware/**` (Tracks A/B), `GUI/**` (stays with the desktop
app until the host replaces it), `src/OpenHardwareMonitor.Contracts` (shared schema).

## What is here

A minimal generic-host skeleton that already has the shape of the extraction target:

- `SensorPollingService` — the UI-less polling loop (`BackgroundService`) that replaces
  `GUI/MainForm.cs` `timer_Tick`.
- `ISensorSnapshotSource` — where the `Computer` traversal will live.
- `ISnapshotSink` — the fan-out seam the WMI provider, the web API (Track D), the broker
  producers (Track E) and the telemetry exporters (Track F) plug into.

## TODO

1. Extract the orchestration from `GUI/MainForm.cs` into this host: the `timer_Tick`
   cadence, `Computer.Accept(UpdateVisitor)`, and the wiring of `wmiProvider`, the HTTP
   server and `Utilities/Logger.cs`.
2. Replace `StubSensorSnapshotSource` with a real source built on `IComputer`/`IVisitor`
   that maps `ISensor` to `SensorDto` (add the ProjectReference to
   `OpenHardwareMonitorLib` once Track A has retargeted it).
3. Move settings out of `Utilities/PersistentSettings.cs` into
   `Microsoft.Extensions.Configuration` (`appsettings.json` + environment variables).
4. Support running as a Windows Service and as a systemd unit.
5. Leave `GUI/MainForm.cs` in place until the host is at parity; the desktop app then
   becomes a client of the host instead of its owner.
