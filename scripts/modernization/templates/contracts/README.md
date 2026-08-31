# OpenHardwareMonitor.Contracts

Frozen sensor data model shared by every modernization track. It is derived from
`Hardware/ISensor.cs` and contains DTOs and the `SensorType` enum only — no behaviour,
no dependency on `OpenHardwareMonitorLib`, no Windows-specific API.

## Rules

- **Owned by nobody, changed by everybody together.** Any change to this project is a
  cross-track change: open a PR that all track owners review.
- `SensorType` values are frozen. Never reorder or reuse numeric values; append new
  sensor types with the next free value.
- Additive schema changes bump the minor part of `SensorSchema.Version`; breaking
  changes bump the major part.
- `tests/OpenHardwareMonitor.Contracts.Tests` pins the enum names and values, so an
  accidental change fails CI.

Target framework is `netstandard2.0` so both the `net48` desktop code and the `net8.0`
host/API/messaging/observability projects can reference it.
