# Open Hardware Monitor

Open Hardware Monitor reads the temperature, voltage, fan, load, clock and power
sensors of a computer. This fork targets **.NET 8** and runs its monitoring
library and a console/web host on **Linux** in addition to the Windows GUI.

## Project layout

| Project | Target | Platform | Description |
| --- | --- | --- | --- |
| `OpenHardwareMonitorLib.csproj` | `net8.0` | cross-platform | Sensor and hardware monitoring library. Windows-only code paths (WMI, registry, WinRing0) are guarded at runtime. |
| `OpenHardwareMonitor.csproj` | `net8.0-windows` | Windows | The WinForms GUI (`UseWindowsForms`), tray icon, gadget, plots and the web server UI. |
| `Console/OpenHardwareMonitor.Console.csproj` | `net8.0` | cross-platform | Console/web host for Linux (and Windows) that prints sensors or serves them over HTTP. |
| `Tests/OpenHardwareMonitor.Tests.csproj` | `net8.0` | cross-platform | xUnit test suite. |
| `External/Aga.Controls`, `External/OxyPlot/OxyPlot.WindowsForms` | `net8.0-windows` | Windows | GUI dependencies. |
| `External/OxyPlot/OxyPlot` | `net8.0` | cross-platform | Plotting core. |

`global.json` pins the .NET 8 SDK; shared MSBuild properties live in
`Directory.Build.props`.

## Building

Everything (requires Windows for the WinForms projects):

```sh
dotnet build OpenHardwareMonitor.sln -c Release
```

The cross-platform subset (library, console host, tests) — this is what CI
builds on Linux:

```sh
dotnet build OpenHardwareMonitor.Linux.slnf -c Release
```

## Running on Linux

```sh
dotnet run --project Console/OpenHardwareMonitor.Console.csproj -- --help
```

Options:

* `--port <n>` — serve the sensor data on `http://+:<n>/` (`/`, `/data.json`,
  `/report.txt`)
* `--interval <ms>` — sensor update interval, default `1000`
* `--print` — keep printing the sensor tree while serving
* `--json` — print the sensor tree as JSON and exit
* `--report` — print the full hardware report and exit
* `--help`

Without `--port` a single sensor snapshot is printed.

### Linux privileges and kernel modules

Sensors that need low-level access read the following device files, all of which
normally require root:

| Access | Path | Notes |
| --- | --- | --- |
| MSR (CPU temperature, clocks, power) | `/dev/cpu/<n>/msr` | needs the `msr` kernel module: `sudo modprobe msr` |
| PCI configuration (memory controller, chipset) | `/sys/bus/pci/devices/0000:<bus>:<dev>.<fn>/config` | root only |
| ISA I/O ports (super I/O chips) | `/dev/port` | root only |
| lm-sensors (mainboard, fans) | `/sys/class/hwmon/` | readable without root on most distributions |
| CPU load | `/proc/stat` | no privileges required |

```sh
sudo modprobe msr
sudo dotnet run --project Console/OpenHardwareMonitor.Console.csproj -- --port 8085
```

### Known limitations on Linux

* Without root or without the `msr` module the low-level backend stays closed.
  Enumeration still succeeds and the remaining sensors (CPU load from
  `/proc/stat`, hwmon, disks where readable) are reported; MSR/PCI-based
  sensors (temperature, clocks, power) are simply missing. Nothing throws in
  that situation.
* `Hardware/LinuxRing0.cs` implements MSR read/write, PCI configuration
  read/write and `/dev/port` access. The WinRing0 kernel driver
  (`Hardware/KernelDriver.cs`) and the embedded `WinRing0*.sys` drivers remain
  Windows-only.
* NVIDIA/ATI GPU, SMART (WMI), Heatmaster, Task Scheduler and startup
  registration are Windows-only and no-op elsewhere.
* The WinForms GUI is Windows-only by design; use the console host on Linux.

## Tests

```sh
dotnet test Tests/OpenHardwareMonitor.Tests.csproj -c Release
```

The suite covers pure logic only — no hardware, driver or root access is
required, so it runs identically on Windows and Linux:

* AMD family 17h multiplier math including the zero-divisor guard
* `Ring0.GetPciAddress` and the packing/size of the WinRing0 ioctl input structs
* `Collections.ReadOnlyArray` and `Collections.ListSet`
* `Utilities.HttpUtility` URL encoding (including the chunked long-input path)
* `Utilities.PersistentSettings` parsing, saving, backup recovery and malformed
  value handling
* `Hardware.OperatingSystem` platform detection consistency
* `Hardware.Computer` open/enumerate/update/report/close without a driver,
  verifying graceful degradation

## CI

`.github/workflows/ci.yml` builds and tests on a `windows-latest` +
`ubuntu-latest` matrix: the full solution on Windows, the Linux solution filter
on Linux, and `dotnet test` on both.
