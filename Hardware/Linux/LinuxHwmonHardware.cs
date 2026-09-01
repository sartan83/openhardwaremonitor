/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.Collections.Generic;

namespace OpenHardwareMonitor.Hardware.Linux {

  /// <summary>
  /// One /sys/class/hwmon device: the Linux equivalent of the SuperIO chips the Windows
  /// build reaches through WinRing0.
  /// </summary>
  internal sealed class LinuxHwmonHardware : Hardware {

    private readonly HwmonDevice device;
    private readonly List<Sensor> sensors = new List<Sensor>();

    public LinuxHwmonHardware(HwmonDevice device, ISettings settings)
      : base(device.Name, new Identifier("linuxhwmon", device.Key), settings) {
      this.device = device;

      Dictionary<SensorType, int> indices = new Dictionary<SensorType, int>();
      foreach (HwmonInput input in device.Inputs) {
        indices.TryGetValue(input.SensorType, out int next);
        indices[input.SensorType] = next + 1;

        sensors.Add(new Sensor(
          input.Label, next, input.SensorType, this, settings));
      }

      Update();
    }

    public override HardwareType HardwareType {
      get { return HardwareType.SuperIO; }
    }

    public override void Update() {
      for (int i = 0; i < sensors.Count; i++) {
        float? value = device.Inputs[i].Read();
        // a sensor whose sysfs file stopped answering reports no value rather than the
        // last reading, so consumers never mistake a stale number for a live one
        sensors[i].Value = value;
        if (value.HasValue)
          ActivateSensor(sensors[i]);
        else
          DeactivateSensor(sensors[i]);
      }
    }

    public override string GetReport() {
      return "Linux hwmon device: " + device.Path + " (" + device.Inputs.Count +
        " input(s))" + Environment.NewLine;
    }
  }
}
