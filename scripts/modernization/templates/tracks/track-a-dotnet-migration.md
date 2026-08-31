# Track A — .NET migration

Branch: `track/dotnet-migration`

## Owns (only this track edits these paths)

- `Hardware/**`
- `Collections/**`
- `OpenHardwareMonitorLib.csproj`
- `LangVersion` in `Directory.Build.props`

Every other track treats these paths as read-only and codes against
`src/OpenHardwareMonitor.Contracts` instead.

## Starting point

The base commit already converted both root projects to SDK-style on `net48`, moved
package versions to `Directory.Packages.props` and froze the sensor schema in
`OpenHardwareMonitor.Contracts`. Nothing has been retargeted yet — that is this track.

## TODO

1. Retarget `OpenHardwareMonitorLib.csproj` to `net8.0` (interim: multi-target
   `net48;net8.0-windows` so `OpenHardwareMonitor.csproj`, the WinForms app, keeps
   building while the library moves).
2. Raise `<LangVersion>` in `Directory.Build.props` from `7.3` to `latest`, then enable
   `<Nullable>` for the library once the analyzer noise is triaged.
3. Replace `System.Management` usage with the `System.Management` NuGet package
   (Windows-only) behind the OS seam Track B is extending, or move it out of the
   cross-platform code paths.
4. Audit `Hardware/**` P/Invoke for `net8.0`: `DllImport` search paths,
   `Marshal.SizeOf<T>()`, `SafeHandle` usage, and struct layout on 64-bit.
5. Add `[SupportedOSPlatform("windows")]` where Windows-only APIs remain so the
   analyzer, not runtime, reports the platform boundary.
6. Keep `Hardware/WinRing0.sys` and `Hardware/WinRing0x64.sys` embedded — the SDK-style
   project lists them explicitly and CI diffs the embedded-resource set.

## Coordination

- Adding a new sensor type means changing `src/OpenHardwareMonitor.Contracts` — that is
  a shared file, so it needs a cross-track PR (see the Contracts README).
- Retargeting the library will unblock Tracks C, D, E and F, which currently reference
  only the contracts project. Announce the commit that does it.
