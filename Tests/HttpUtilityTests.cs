/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using OpenHardwareMonitor.Utilities;
using Xunit;

namespace OpenHardwareMonitor.Tests {

  public class HttpUtilityTests {

    [Theory]
    [InlineData("", "")]
    [InlineData("abc", "abc")]
    [InlineData("a b", "a%20b")]
    [InlineData("a+b", "a%2Bb")]
    [InlineData("a&b=c", "a%26b%3Dc")]
    [InlineData("\u00B0C", "%C2%B0C")]
    public void UrlEncode_EscapesReservedCharacters(string input,
      string expected)
    {
      Assert.Equal(expected, HttpUtility.UrlEncode(input));
    }

    [Fact]
    public void UrlEncode_HandlesInputLongerThanTheChunkSize() {
      // Uri.EscapeDataString used to throw for very long strings, which is
      // why the implementation encodes the input in 32765 character chunks.
      string input = new string('a', 32765) + new string(' ', 10);

      string encoded = HttpUtility.UrlEncode(input);

      Assert.Equal(32765 + 10 * 3, encoded.Length);
      Assert.EndsWith("%20", encoded);
      Assert.Equal(input, Uri.UnescapeDataString(encoded));
    }

    [Fact]
    public void UrlEncode_RoundTripsAReportLikePayload() {
      string report = "Open Hardware Monitor Report\r\n" +
        "Temperature: 42.5 \u00B0C\r\nLoad: 13 %\r\n";

      Assert.Equal(report,
        Uri.UnescapeDataString(HttpUtility.UrlEncode(report)));
    }
  }
}
