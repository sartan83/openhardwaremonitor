/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Globalization;
using System.Threading;
using OpenHardwareMonitor.Hardware;
using OpenHardwareMonitor.Utilities;

namespace OpenHardwareMonitor.Console {

  public static class Program {

    public static int Main(string[] args) {
      Options options;
      if (!Options.TryParse(args, out options)) {
        System.Console.Error.WriteLine(Options.Usage);
        return 1;
      }

      if (options.ShowHelp) {
        System.Console.WriteLine(Options.Usage);
        return 0;
      }

      PersistentSettings settings = new PersistentSettings();
      Computer computer = new Computer(settings);
      computer.MainboardEnabled = true;
      computer.CPUEnabled = true;
      computer.RAMEnabled = true;
      computer.GPUEnabled = true;
      computer.FanControllerEnabled = true;
      computer.HDDEnabled = true;

      computer.Open();

      UpdateVisitor updateVisitor = new UpdateVisitor();

      try {
        if (options.Report) {
          computer.Accept(updateVisitor);
          System.Console.Write(computer.GetReport());
          return 0;
        }

        if (options.Json) {
          computer.Accept(updateVisitor);
          System.Console.WriteLine(SensorJson.Generate(computer, "Sensor"));
          return 0;
        }

        if (options.Port.HasValue)
          return RunServer(computer, updateVisitor, options);

        computer.Accept(updateVisitor);
        SensorPrinter.Print(computer, System.Console.Out);
        return 0;
      } finally {
        computer.Close();
      }
    }

    private static int RunServer(Computer computer,
      UpdateVisitor updateVisitor, Options options)
    {
      using (SensorHttpServer server =
        new SensorHttpServer(computer, updateVisitor, options.Port.Value))
      {
        try {
          server.Start();
        } catch (Exception e) {
          System.Console.Error.WriteLine(
            "Could not listen on port " + options.Port.Value + ": " +
            e.Message);
          return 1;
        }

        System.Console.WriteLine("Listening on http://localhost:" +
          options.Port.Value + "/ (Ctrl+C to stop)");

        ManualResetEventSlim stop = new ManualResetEventSlim(false);
        System.Console.CancelKeyPress += delegate(object sender,
          ConsoleCancelEventArgs e)
        {
          e.Cancel = true;
          stop.Set();
        };

        while (!stop.IsSet) {
          computer.Accept(updateVisitor);
          if (options.Print)
            SensorPrinter.Print(computer, System.Console.Out);
          stop.Wait(options.Interval);
        }
      }

      return 0;
    }

    internal sealed class Options {

      public const string Usage =
        "Usage: OpenHardwareMonitor.Console [options]\n" +
        "\n" +
        "  --port <n>       serve the sensor data on http://+:<n>/ " +
        "(/, /data.json, /report.txt)\n" +
        "  --interval <ms>  sensor update interval, default 1000\n" +
        "  --print          keep printing the sensor tree while serving\n" +
        "  --json           print the sensor tree as JSON and exit\n" +
        "  --report         print the full hardware report and exit\n" +
        "  --help           show this help\n" +
        "\n" +
        "Without --port a single sensor snapshot is printed.\n" +
        "On Linux, MSR and PCI based sensors require the msr kernel module " +
        "and root privileges.";

      public int? Port { get; private set; }
      public int Interval { get; private set; }
      public bool Print { get; private set; }
      public bool Json { get; private set; }
      public bool Report { get; private set; }
      public bool ShowHelp { get; private set; }

      public static bool TryParse(string[] args, out Options options) {
        Options result = new Options();
        result.Interval = 1000;

        for (int i = 0; i < args.Length; i++) {
          switch (args[i]) {
            case "--port":
              int port;
              if (!TryParseValue(args, ref i, out port) ||
                port < 1 || port > 65535)
              {
                options = null;
                return false;
              }
              result.Port = port;
              break;
            case "--interval":
              int interval;
              if (!TryParseValue(args, ref i, out interval) || interval < 100) {
                options = null;
                return false;
              }
              result.Interval = interval;
              break;
            case "--print":
              result.Print = true;
              break;
            case "--json":
              result.Json = true;
              break;
            case "--report":
              result.Report = true;
              break;
            case "--help":
            case "-h":
              result.ShowHelp = true;
              break;
            default:
              options = null;
              return false;
          }
        }

        options = result;
        return true;
      }

      private static bool TryParseValue(string[] args, ref int index,
        out int value)
      {
        value = 0;
        if (index + 1 >= args.Length)
          return false;
        index++;
        return int.TryParse(args[index], NumberStyles.Integer,
          CultureInfo.InvariantCulture, out value);
      }
    }
  }
}
