/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.Collections.Generic;

namespace OpenHardwareMonitor.Hardware.Linux {

  /// <summary>
  /// CPU hardware backed by /proc/stat (load), /proc/cpuinfo (clocks) and the
  /// coretemp/k10temp hwmon devices (temperatures).
  /// </summary>
  internal sealed class LinuxCpu : Hardware {

    /// <summary>
    /// hwmon drivers whose temperatures belong to this node; <see cref="LinuxHwmonGroup"/>
    /// skips the same list so no device is published twice.
    /// </summary>
    internal static readonly string[] CpuHwmonNames =
      { "coretemp", "k10temp", "zenpower", "cpu_thermal", "acpitz" };

    private readonly Sensor totalLoad;
    private readonly List<Sensor> coreLoads = new List<Sensor>();
    private readonly List<Sensor> coreClocks = new List<Sensor>();
    private readonly List<Sensor> temperatures = new List<Sensor>();
    private readonly List<HwmonInput> temperatureInputs = new List<HwmonInput>();

    private IReadOnlyList<CpuTimes> previous;

    public LinuxCpu(ISettings settings)
      : base(GetName(), new Identifier("linuxcpu", "0"), settings) {
      previous = ProcFs.ParseStat(ProcFs.TryReadFile("/proc/stat"));

      totalLoad = new Sensor("CPU Total", 0, SensorType.Load, this, settings);

      for (int i = 1; i < previous.Count; i++) {
        coreLoads.Add(new Sensor(
          "CPU Core #" + i, i, SensorType.Load, this, settings));
      }

      IReadOnlyList<float> clocks =
        ProcFs.ParseCpuMHz(ProcFs.TryReadFile("/proc/cpuinfo"));
      for (int i = 0; i < clocks.Count; i++) {
        coreClocks.Add(new Sensor(
          "CPU Core #" + (i + 1), i, SensorType.Clock, this, settings));
      }

      foreach (HwmonDevice device in HwmonDevice.Enumerate(
        DriverPaths.Current.HardwareMonitorRoot)) {
        if (Array.IndexOf(CpuHwmonNames, device.Name) < 0)
          continue;

        foreach (HwmonInput input in device.Inputs) {
          if (input.SensorType != SensorType.Temperature)
            continue;

          temperatureInputs.Add(input);
          temperatures.Add(new Sensor(input.Label, temperatures.Count,
            SensorType.Temperature, this, settings));
        }
      }

      Update();
    }

    public override HardwareType HardwareType {
      get { return HardwareType.CPU; }
    }

    public override void Update() {
      IReadOnlyList<CpuTimes> current =
        ProcFs.ParseStat(ProcFs.TryReadFile("/proc/stat"));

      if (current.Count > 0 && previous.Count == current.Count) {
        totalLoad.Value = current[0].LoadSince(previous[0]);
        ActivateSensor(totalLoad);

        for (int i = 0; i < coreLoads.Count && i + 1 < current.Count; i++) {
          coreLoads[i].Value = current[i + 1].LoadSince(previous[i + 1]);
          ActivateSensor(coreLoads[i]);
        }
      }

      previous = current.Count > 0 ? current : previous;

      IReadOnlyList<float> clocks =
        ProcFs.ParseCpuMHz(ProcFs.TryReadFile("/proc/cpuinfo"));
      for (int i = 0; i < coreClocks.Count && i < clocks.Count; i++) {
        coreClocks[i].Value = clocks[i];
        ActivateSensor(coreClocks[i]);
      }

      for (int i = 0; i < temperatures.Count; i++) {
        float? value = temperatureInputs[i].Read();
        temperatures[i].Value = value;
        if (value.HasValue)
          ActivateSensor(temperatures[i]);
        else
          DeactivateSensor(temperatures[i]);
      }
    }

    public override string GetReport() {
      return "Linux CPU: /proc/stat, /proc/cpuinfo, " +
        temperatureInputs.Count + " hwmon temperature input(s)" +
        Environment.NewLine;
    }

    private static string GetName() {
      string model = ProcFs.ParseCpuModel(ProcFs.TryReadFile("/proc/cpuinfo"));
      return string.IsNullOrEmpty(model) ? "CPU" : model;
    }
  }
}
