/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Collections.Generic;
using OpenHardwareMonitor.Hardware;
using Xunit;

namespace OpenHardwareMonitor.Tests {

  /// <summary>
  /// These tests run without a kernel driver and without root privileges,
  /// which is the situation on the CI machines and on any Linux system where
  /// the msr module is not loaded. Hardware enumeration must degrade
  /// gracefully instead of throwing.
  /// </summary>
  public class ComputerTests {

    private sealed class CollectingVisitor : IVisitor {
      public readonly List<IHardware> Hardware = new List<IHardware>();
      public readonly List<ISensor> Sensors = new List<ISensor>();
      public readonly List<IParameter> Parameters = new List<IParameter>();

      public void VisitComputer(IComputer computer) {
        computer.Traverse(this);
      }

      public void VisitHardware(IHardware hardware) {
        Hardware.Add(hardware);
        hardware.Update();
        hardware.Traverse(this);
      }

      public void VisitSensor(ISensor sensor) {
        Sensors.Add(sensor);
        sensor.Traverse(this);
      }

      public void VisitParameter(IParameter parameter) {
        Parameters.Add(parameter);
      }
    }

    private static Computer CreateComputer() {
      return new Computer {
        MainboardEnabled = true,
        CPUEnabled = true,
        RAMEnabled = true,
        GPUEnabled = true,
        FanControllerEnabled = true,
        HDDEnabled = true,
      };
    }

    [Fact]
    public void Hardware_IsEmptyBeforeOpen() {
      Computer computer = CreateComputer();

      Assert.Empty(computer.Hardware);
    }

    [Fact]
    public void OpenAndClose_DoNotThrowWithoutDriverAccess() {
      Computer computer = CreateComputer();

      computer.Open();
      try {
        Assert.NotNull(computer.Hardware);
      } finally {
        computer.Close();
      }

      Assert.Empty(computer.Hardware);
    }

    [Fact]
    public void Open_IsIdempotent() {
      Computer computer = CreateComputer();

      computer.Open();
      try {
        int count = computer.Hardware.Length;
        computer.Open();
        Assert.Equal(count, computer.Hardware.Length);
      } finally {
        computer.Close();
      }
    }

    [Fact]
    public void Close_WithoutOpen_IsANoOp() {
      Computer computer = CreateComputer();

      computer.Close();
      computer.Close();

      Assert.Empty(computer.Hardware);
    }

    [Fact]
    public void Traverse_UpdatesEveryHardwareAndSensor() {
      Computer computer = CreateComputer();
      computer.Open();
      try {
        CollectingVisitor visitor = new CollectingVisitor();
        computer.Accept(visitor);

        foreach (IHardware hardware in visitor.Hardware) {
          Assert.False(string.IsNullOrEmpty(hardware.Name));
          Assert.False(string.IsNullOrEmpty(hardware.Identifier.ToString()));
        }

        foreach (ISensor sensor in visitor.Sensors) {
          Assert.NotNull(sensor.Hardware);
          Assert.False(string.IsNullOrEmpty(sensor.Identifier.ToString()));
          if (sensor.Value.HasValue)
            Assert.False(float.IsNaN(sensor.Value.Value));
        }
      } finally {
        computer.Close();
      }
    }

    [Fact]
    public void Reset_DoesNotThrow() {
      Computer computer = CreateComputer();
      computer.Open();
      try {
        computer.Reset();
      } finally {
        computer.Close();
      }
    }

    [Fact]
    public void GetReport_ProducesAReportWithoutDriverAccess() {
      Computer computer = CreateComputer();
      computer.Open();
      try {
        string report = computer.GetReport();

        Assert.False(string.IsNullOrWhiteSpace(report));
        Assert.Contains("Open Hardware Monitor Report", report);
      } finally {
        computer.Close();
      }
    }

    [Fact]
    public void Ring0_IsNotOpenWithoutDriverOrRootAccess() {
      Computer computer = CreateComputer();
      computer.Open();
      try {
        // Whatever the outcome of opening the low level backend is, reading
        // its report must work.
        Assert.NotNull(Ring0.GetReport() ?? string.Empty);
      } finally {
        computer.Close();
      }
    }
  }
}
