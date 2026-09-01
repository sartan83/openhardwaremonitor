# Linux support

The library multi-targets `net48;net8.0` and `Computer` now has two hardware paths.

## Platform seams

| Seam | Windows | Linux |
| --- | --- | --- |
| `OperatingSystem` | `IsWindows` | `IsLinux` (`IsUnix` kept for the legacy call sites) |
| `IDriverPaths` (`Hardware/DriverPaths.cs`) | `WindowsDriverPaths`: WinRing0 is extracted next to the assembly, otherwise to `%TEMP%` | `LinuxDriverPaths`: no kernel driver, sensors are read from `/sys/class/hwmon` |
| `Computer.Open()` | `Ring0`/`Opcode` + mainboard/CPU/RAM/GPU/HDD groups | Linux groups only; no WinRing0, WMI, registry or SMBIOS access |

WinRing0 stays vendored and Windows-only: on Linux the kernel already exposes the same
counters, so no driver is installed.

## Linux sensor sources

| Group | Source | Sensors |
| --- | --- | --- |
| `LinuxCpuGroup` | `/proc/stat`, `/proc/cpuinfo`, `coretemp`/`k10temp`/`zenpower`/`cpu_thermal`/`acpitz` hwmon devices | total and per-core `Load`, per-core `Clock`, package/core `Temperature` |
| `LinuxMemoryGroup` | `/proc/meminfo` | memory `Load`, used/available `Data` |
| `LinuxHwmonGroup` | every other `/sys/class/hwmon/hwmonN` device | `Temperature` (`temp*_input`), `Fan` (`fan*_input`), `Voltage` (`in*_input`), `Power` (`power*_input`), labelled from `*_label` |

Every reading is exposed through the frozen `OpenHardwareMonitor.Contracts` schema, so the
host, the API and the future messaging/observability tracks see one shape on both
platforms. Containers and VMs without hwmon devices simply report CPU and memory.

## Running

```bash
# headless host, one snapshot per second to the console
dotnet run --project src/OpenHardwareMonitor.Host

# API + dashboard (hosts the polling loop in-process)
ASPNETCORE_URLS=http://localhost:5080 dotnet run --project src/OpenHardwareMonitor.Api
curl localhost:5080/healthz
curl localhost:5080/api/v1/sensors
```

The polling interval is configuration-driven (`SensorPolling:Interval`); a zero or
negative value falls back to one second.

## API exposure

A snapshot names the machine and its hardware, so `/api/v1/snapshot` and
`/api/v1/sensors` are never served anonymously to a remote caller:

* the default binding is `http://127.0.0.1:5000` (`Urls` in `appsettings.json`) and
  without an API key the telemetry endpoints answer loopback requests only;
* set `Api:Key` (e.g. `Api__Key=…`) to serve remote callers, which must then send the
  same value in `X-Api-Key`;
* Swagger is a development aid and is only mapped when `ASPNETCORE_ENVIRONMENT` is
  `Development`; outside it the app enables HSTS and HTTPS redirection, so a remote
  deployment must configure an HTTPS endpoint;
* `/healthz` is a bare liveness probe and reveals nothing about the machine.
