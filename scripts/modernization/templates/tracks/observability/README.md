# Track F — observability

Branch: `track/observability`

## Owns (only this track edits these paths)

- `src/OpenHardwareMonitor.Observability/**` (this project)

Cross-cutting track: it provides the wrappers, it does not edit other tracks' files.
Call sites in `GUI/**`, `Utilities/Logger.cs` and the host are migrated by a joint PR
with the owning track once the wrappers are stable.

## What is here

- `Telemetry` — the single `ActivitySource` and `Meter` used repository-wide.
- `SensorMetricRecorder` — maps a `ComputerSnapshotDto` to metrics tagged with machine,
  hardware and sensor type.
- `AddOpenHardwareMonitorObservability(serviceName)` — logging/metrics/tracing wiring
  with OTLP export driven by the `OTEL_EXPORTER_OTLP_*` environment variables.

## TODO

1. Replace the text reports produced by `IHardware.GetReport()` / `Computer.GetReport()`
   with structured logs and a diagnostic endpoint.
2. Replace the CSV logging in `Utilities/Logger.cs` with metrics export (keep CSV behind
   a flag for existing users).
3. Replace the crash-report POST in `GUI/CrashForm.cs` with exception telemetry.
4. Add exemplars/health checks for the API (Track D) and delivery metrics for the broker
   producers (Track E).
5. Document the metric names and tags here — they become a public contract once
   dashboards depend on them.
