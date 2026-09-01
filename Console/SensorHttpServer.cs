/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Net;
using System.Text;
using System.Threading;
using OpenHardwareMonitor.Hardware;

namespace OpenHardwareMonitor.Console {

  /// <summary>
  /// A minimal cross-platform HTTP endpoint that publishes the sensor tree as
  /// JSON. It uses <see cref="HttpListener"/>, which is supported on Linux.
  /// </summary>
  internal sealed class SensorHttpServer : IDisposable {

    private readonly IComputer computer;
    private readonly IVisitor updateVisitor;
    private readonly HttpListener listener;
    private readonly Thread thread;
    private volatile bool running;

    public SensorHttpServer(IComputer computer, IVisitor updateVisitor,
      int port)
    {
      this.computer = computer;
      this.updateVisitor = updateVisitor;
      this.Port = port;

      listener = new HttpListener();
      listener.IgnoreWriteExceptions = true;
      listener.Prefixes.Add("http://+:" + port + "/");

      thread = new Thread(Listen);
      thread.IsBackground = true;
      thread.Name = "SensorHttpServer";
    }

    public int Port { get; private set; }

    public void Start() {
      running = true;
      listener.Start();
      thread.Start();
    }

    private void Listen() {
      while (running) {
        HttpListenerContext context;
        try {
          context = listener.GetContext();
        } catch (HttpListenerException) {
          return;
        } catch (InvalidOperationException) {
          return;
        }

        try {
          Handle(context);
        } catch (Exception e) {
          Log("Failed to handle a request: " + e.Message);
        }
      }
    }

    private void Handle(HttpListenerContext context) {
      string path = context.Request.Url == null
        ? "/" : context.Request.Url.AbsolutePath;

      switch (path) {
        case "/":
        case "/index.html":
          Respond(context, "text/html", IndexPage);
          return;
        case "/data.json":
          computer.Accept(updateVisitor);
          Respond(context, "application/json",
            SensorJson.Generate(computer, "Sensor"));
          return;
        case "/report.txt":
          Respond(context, "text/plain", computer.GetReport());
          return;
        default:
          context.Response.StatusCode = (int)HttpStatusCode.NotFound;
          context.Response.Close();
          return;
      }
    }

    private static void Respond(HttpListenerContext context,
      string contentType, string content)
    {
      byte[] buffer = Encoding.UTF8.GetBytes(content);
      context.Response.ContentType = contentType;
      context.Response.ContentEncoding = Encoding.UTF8;
      context.Response.ContentLength64 = buffer.Length;
      context.Response.OutputStream.Write(buffer, 0, buffer.Length);
      context.Response.Close();
    }

    private static void Log(string message) {
      System.Console.Error.WriteLine(message);
    }

    private const string IndexPage =
      "<!DOCTYPE html>\n" +
      "<html><head><meta charset=\"utf-8\">" +
      "<title>Open Hardware Monitor</title>" +
      "<style>body{font-family:sans-serif}li{list-style:none}</style>" +
      "</head><body><h1>Open Hardware Monitor</h1><div id=\"tree\"></div>" +
      "<script>\n" +
      "function render(node){var li=document.createElement('li');" +
      "li.textContent=node.Text+(node.Value?' : '+node.Value:'');" +
      "if(node.Children&&node.Children.length){var ul=" +
      "document.createElement('ul');node.Children.forEach(function(c){" +
      "ul.appendChild(render(c));});li.appendChild(ul);}return li;}\n" +
      "function refresh(){fetch('data.json').then(function(r){" +
      "return r.json();}).then(function(d){var ul=" +
      "document.createElement('ul');ul.appendChild(render(d));" +
      "var t=document.getElementById('tree');t.innerHTML='';" +
      "t.appendChild(ul);});}\n" +
      "refresh();setInterval(refresh,2000);\n" +
      "</script></body></html>";

    public void Dispose() {
      running = false;
      try {
        listener.Stop();
        listener.Close();
      } catch (ObjectDisposedException) {
      }
    }
  }
}
