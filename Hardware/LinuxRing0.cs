/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.
 
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace OpenHardwareMonitor.Hardware {

  /// <summary>
  /// Linux counterpart of the WinRing0 kernel driver. MSRs are read through
  /// /dev/cpu/&lt;cpu&gt;/msr (msr kernel module, root only) and PCI configuration
  /// space through /sys/bus/pci/devices/&lt;address&gt;/config (root only). I/O ports
  /// are accessed through /dev/port.
  /// </summary>
  internal sealed class LinuxRing0 : IDisposable {

    private readonly Dictionary<int, SafeFileHandle> msrHandles =
      new Dictionary<int, SafeFileHandle>();
    private readonly Dictionary<uint, SafeFileHandle> pciHandles =
      new Dictionary<uint, SafeFileHandle>();
    private SafeFileHandle portHandle;
    private bool portHandleUnavailable;
    private bool disposed;

    /// <summary>
    /// Opens the Linux hardware access back end, or returns null if the current
    /// process cannot access any of the required device files.
    /// </summary>
    public static LinuxRing0 TryOpen(StringBuilder report) {
      var ring0 = new LinuxRing0();
      if (ring0.GetMsrHandle(0) != null)
        return ring0;

      ring0.Dispose();
      report.AppendLine("Status: /dev/cpu/0/msr is not accessible");
      report.AppendLine(
        "Hint: load the msr kernel module and run as root for MSR access");
      return null;
    }

    private SafeFileHandle GetMsrHandle(int cpu) {
      if (msrHandles.TryGetValue(cpu, out SafeFileHandle handle))
        return handle;

      handle = TryOpenHandle("/dev/cpu/" + cpu.ToString(
        CultureInfo.InvariantCulture) + "/msr", FileAccess.ReadWrite);
      msrHandles.Add(cpu, handle);
      return handle;
    }

    private SafeFileHandle GetPciHandle(uint pciAddress) {
      if (pciHandles.TryGetValue(pciAddress, out SafeFileHandle handle))
        return handle;

      // The address does not carry a PCI domain, only domain 0000 is supported.
      string name = string.Format(CultureInfo.InvariantCulture,
        "/sys/bus/pci/devices/0000:{0:x2}:{1:x2}.{2:x}/config",
        (pciAddress >> 8) & 0xFF, (pciAddress >> 3) & 0x1F, pciAddress & 7);

      handle = TryOpenHandle(name, FileAccess.ReadWrite);
      pciHandles.Add(pciAddress, handle);
      return handle;
    }

    private SafeFileHandle GetPortHandle() {
      if (portHandle != null || portHandleUnavailable)
        return portHandle;

      portHandle = TryOpenHandle("/dev/port", FileAccess.ReadWrite);
      portHandleUnavailable = portHandle == null;
      return portHandle;
    }

    private static SafeFileHandle TryOpenHandle(string path,
      FileAccess access) 
    {
      try {
        return File.OpenHandle(path, FileMode.Open, access);
      } catch (IOException) {
        return null;
      } catch (UnauthorizedAccessException) {
        return null;
      } catch (NotSupportedException) {
        return null;
      }
    }

    private static bool Read(SafeFileHandle handle, long offset,
      Span<byte> buffer) 
    {
      if (handle == null)
        return false;

      try {
        return RandomAccess.Read(handle, buffer, offset) == buffer.Length;
      } catch (IOException) {
        return false;
      } catch (UnauthorizedAccessException) {
        return false;
      }
    }

    private static bool Write(SafeFileHandle handle, long offset,
      ReadOnlySpan<byte> buffer) 
    {
      if (handle == null)
        return false;

      try {
        RandomAccess.Write(handle, buffer, offset);
        return true;
      } catch (IOException) {
        return false;
      } catch (UnauthorizedAccessException) {
        return false;
      }
    }

    public bool Rdmsr(uint index, out uint eax, out uint edx) {
      eax = 0;
      edx = 0;

      Span<byte> buffer = stackalloc byte[8];
      if (!Read(GetMsrHandle(GetCurrentProcessor()), index, buffer))
        return false;

      ulong value = BitConverter.ToUInt64(buffer);
      eax = (uint)(value & 0xFFFFFFFF);
      edx = (uint)((value >> 32) & 0xFFFFFFFF);
      return true;
    }

    public bool Wrmsr(uint index, uint eax, uint edx) {
      Span<byte> buffer = stackalloc byte[8];
      BitConverter.TryWriteBytes(buffer, ((ulong)edx << 32) | eax);
      return Write(GetMsrHandle(GetCurrentProcessor()), index, buffer);
    }

    public bool ReadPciConfig(uint pciAddress, uint regAddress,
      out uint value) 
    {
      value = 0;

      Span<byte> buffer = stackalloc byte[4];
      if (!Read(GetPciHandle(pciAddress), regAddress, buffer))
        return false;

      value = BitConverter.ToUInt32(buffer);
      return true;
    }

    public bool WritePciConfig(uint pciAddress, uint regAddress, uint value) {
      Span<byte> buffer = stackalloc byte[4];
      BitConverter.TryWriteBytes(buffer, value);
      return Write(GetPciHandle(pciAddress), regAddress, buffer);
    }

    public byte ReadIoPort(uint port) {
      Span<byte> buffer = stackalloc byte[1];
      if (!Read(GetPortHandle(), port, buffer))
        return 0;

      return buffer[0];
    }

    public void WriteIoPort(uint port, byte value) {
      Span<byte> buffer = stackalloc byte[1] { value };
      Write(GetPortHandle(), port, buffer);
    }

    private static int GetCurrentProcessor() {
      int cpu = NativeMethods.sched_getcpu();
      return cpu < 0 ? 0 : cpu;
    }

    public void Dispose() {
      if (disposed)
        return;

      disposed = true;

      foreach (SafeFileHandle handle in msrHandles.Values)
        handle?.Dispose();
      msrHandles.Clear();

      foreach (SafeFileHandle handle in pciHandles.Values)
        handle?.Dispose();
      pciHandles.Clear();

      portHandle?.Dispose();
      portHandle = null;
    }

    private static class NativeMethods {
      private const string LIBC = "libc";

      [DllImport(LIBC)]
      public static extern int sched_getcpu();
    }
  }
}
