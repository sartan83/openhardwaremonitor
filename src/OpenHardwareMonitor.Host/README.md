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
- `ComputerSnapshotSource` — opens `Computer`, runs the `UpdateVisitor` traversal and maps
  `ISensor`/`IHardware` onto the frozen contracts. On Linux the readings come from
  sysfs/procfs, on Windows from the existing WinRing0/WMI groups.
- `SnapshotCache` — in-process sink the API (Track D) reads from.
- `ISnapshotSink` — the fan-out seam the WMI provider, the web API (Track D), the broker
  producers (Track E) and the telemetry exporters (Track F) plug into.

## TODO

1. Extract the remaining orchestration from `GUI/MainForm.cs`: the `wmiProvider` wiring
   and `Utilities/Logger.cs` (the `timer_Tick` cadence and the `Computer` traversal are
   already here).
3. Move settings out of `Utilities/PersistentSettings.cs` into
   `Microsoft.Extensions.Configuration` (`appsettings.json` + environment variables).
4. Support running as a Windows Service and as a systemd unit.
5. Leave `GUI/MainForm.cs` in place until the host is at parity; the desktop app then
   becomes a client of the host instead of its owner.

## Running

```bash
dotnet run --project src/OpenHardwareMonitor.Host   # console sink, one snapshot/second
```
