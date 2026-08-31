# Track B — Linux abstraction

Branch: `track/linux-abstraction`

## Owns (only this track edits these paths)

- `Hardware/KernelDriver.cs`
- `Hardware/OperatingSystem.cs`
- `Hardware/ThreadAffinity.cs`
- `External/WinRing0/**`

These four paths are carved out of Track A's `Hardware/**` ownership: Track A must not
edit them, and this track must not edit the rest of `Hardware/**`.

## TODO

1. Extend the `OperatingSystem.IsUnix` seam into an injectable platform abstraction
   (`IPlatform` / `IKernelDriver`) instead of static branching at each call site.
2. Add a Linux driver-install path abstraction next to the Windows SCM implementation
   in `KernelDriver.cs` (`OpenSCManager`/`CreateService`): on Linux the equivalent is
   loading a kernel module or reading `/dev/cpu/*/msr` with `CAP_SYS_RAWIO`.
3. Give `ThreadAffinity.cs` a real Linux implementation on top of the existing `libc`
   interop (`sched_setaffinity`) and cover the group-affinity path on Windows.
4. Keep `External/WinRing0` vendored and Windows-only; the Linux path must not embed or
   attempt to install `WinRing0*.sys`.
5. Add unit tests for the seam using a fake platform so CI covers both branches on
   `ubuntu-latest`.

## Coordination

- Anything you need from `Hardware/**` outside the four owned files: ask Track A rather
  than editing it.
- The abstraction interfaces belong in `Hardware/` (this track), not in
  `src/OpenHardwareMonitor.Contracts`, which stays a pure data schema.
