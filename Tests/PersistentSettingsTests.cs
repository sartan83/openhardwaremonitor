/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Drawing;
using System.IO;
using OpenHardwareMonitor.Utilities;
using Xunit;

namespace OpenHardwareMonitor.Tests {

  public class PersistentSettingsTests : IDisposable {

    private readonly string directory;

    public PersistentSettingsTests() {
      directory = Path.Combine(Path.GetTempPath(),
        "ohm-tests-" + Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(directory);
    }

    public void Dispose() {
      try {
        Directory.Delete(directory, true);
      } catch (IOException) { }
    }

    private string FileName(string name) {
      return Path.Combine(directory, name);
    }

    [Fact]
    public void GetValue_ReturnsTheFallbackForUnknownKeys() {
      PersistentSettings settings = new PersistentSettings();

      Assert.False(settings.Contains("missing"));
      Assert.Equal("fallback", settings.GetValue("missing", "fallback"));
      Assert.Equal(7, settings.GetValue("missing", 7));
      Assert.Equal(1.5f, settings.GetValue("missing", 1.5f));
      Assert.True(settings.GetValue("missing", true));
      Assert.Equal(Color.Red, settings.GetValue("missing", Color.Red));
    }

    [Fact]
    public void SetValue_And_Remove_UpdateTheStore() {
      PersistentSettings settings = new PersistentSettings();

      settings.SetValue("key", "value");
      Assert.True(settings.Contains("key"));
      Assert.Equal("value", settings.GetValue("key", "other"));

      settings.Remove("key");
      Assert.False(settings.Contains("key"));
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllValueTypes() {
      string fileName = FileName("settings.config");
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("text", "a value with \"quotes\" & <markup>");
      settings.SetValue("int", 42);
      settings.SetValue("float", 1.25f);
      settings.SetValue("bool", true);
      settings.SetValue("color", Color.FromArgb(0x11, 0x22, 0x33));

      settings.Save(fileName);
      Assert.True(File.Exists(fileName));

      PersistentSettings loaded = new PersistentSettings();
      loaded.Load(fileName);

      Assert.Equal("a value with \"quotes\" & <markup>",
        loaded.GetValue("text", null));
      Assert.Equal(42, loaded.GetValue("int", 0));
      Assert.Equal(1.25f, loaded.GetValue("float", 0f));
      Assert.True(loaded.GetValue("bool", false));
      Assert.Equal(Color.FromArgb(0x11, 0x22, 0x33),
        loaded.GetValue("color", Color.Black));
    }

    [Fact]
    public void Save_KeepsTheAppSettingsDocumentStructure() {
      string fileName = FileName("structure.config");
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("key", "value");
      settings.Save(fileName);

      string content = File.ReadAllText(fileName);

      Assert.Contains("<configuration>", content);
      Assert.Contains("<appSettings>", content);
      Assert.Contains("<add key=\"key\" value=\"value\" />", content);
    }

    [Fact]
    public void Load_IgnoresMissingFiles() {
      PersistentSettings settings = new PersistentSettings();

      settings.Load(FileName("does-not-exist.config"));

      Assert.False(settings.Contains("anything"));
    }

    [Fact]
    public void Load_FallsBackToTheBackupForCorruptedFiles() {
      string fileName = FileName("corrupted.config");
      PersistentSettings saved = new PersistentSettings();
      saved.SetValue("key", "backup value");
      saved.Save(fileName);
      File.Copy(fileName, fileName + ".backup");
      File.WriteAllText(fileName, "this is not xml");

      PersistentSettings settings = new PersistentSettings();
      settings.Load(fileName);

      Assert.Equal("backup value", settings.GetValue("key", null));
    }

    [Fact]
    public void GetValue_ReturnsTheFallbackForMalformedValues() {
      PersistentSettings settings = new PersistentSettings();
      settings.SetValue("int", "not a number");
      settings.SetValue("float", "not a number");
      settings.SetValue("color", "zzzzzz");

      Assert.Equal(3, settings.GetValue("int", 3));
      Assert.Equal(3.5f, settings.GetValue("float", 3.5f));
      Assert.Equal(Color.Blue, settings.GetValue("color", Color.Blue));
    }
  }
}
