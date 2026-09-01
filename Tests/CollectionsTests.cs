/*
 
  This Source Code Form is subject to the terms of the Mozilla Public
  License, v. 2.0. If a copy of the MPL was not distributed with this
  file, You can obtain one at http://mozilla.org/MPL/2.0/.

*/

using System;
using System.Collections.Generic;
using System.Linq;
using OpenHardwareMonitor.Collections;
using Xunit;

namespace OpenHardwareMonitor.Tests {

  public class ReadOnlyArrayTests {

    [Fact]
    public void Indexer_And_Length_MatchSourceArray() {
      ReadOnlyArray<int> array = new ReadOnlyArray<int>(new[] { 1, 2, 3 });

      Assert.Equal(3, array.Length);
      Assert.Equal(1, array[0]);
      Assert.Equal(3, array[2]);
      Assert.Throws<IndexOutOfRangeException>(() => array[3]);
    }

    [Fact]
    public void ImplicitConversion_WrapsArray() {
      ReadOnlyArray<string> array = new[] { "a", "b" };

      Assert.Equal(new[] { "a", "b" }, array.ToArray());
    }

    [Fact]
    public void ToArray_ReturnsACopy() {
      int[] source = { 1, 2, 3 };
      ReadOnlyArray<int> array = new ReadOnlyArray<int>(source);

      int[] copy = array.ToArray();
      copy[0] = 42;

      Assert.Equal(1, source[0]);
      Assert.Equal(1, array[0]);
    }

    [Fact]
    public void Enumeration_YieldsAllElements() {
      ReadOnlyArray<int> array = new ReadOnlyArray<int>(new[] { 1, 2, 3 });

      Assert.Equal(new[] { 1, 2, 3 }, array.ToList());
      Assert.Equal(3, ((System.Collections.IEnumerable)array)
        .Cast<int>().Count());
    }
  }

  public class ListSetTests {

    [Fact]
    public void Add_IgnoresDuplicates() {
      ListSet<string> set = new ListSet<string>();

      Assert.True(set.Add("a"));
      Assert.False(set.Add("a"));
      Assert.True(set.Add("b"));

      Assert.Equal(2, set.Count);
      Assert.Equal(new[] { "a", "b" }, set.ToArray());
    }

    [Fact]
    public void Remove_ReturnsFalseForUnknownItems() {
      ListSet<string> set = new ListSet<string>();
      set.Add("a");

      Assert.True(set.Remove("a"));
      Assert.False(set.Remove("a"));
      Assert.Equal(0, set.Count);
    }

    [Fact]
    public void Contains_ReflectsAddAndRemove() {
      ListSet<int> set = new ListSet<int>();

      Assert.False(set.Contains(1));
      set.Add(1);
      Assert.True(set.Contains(1));
      set.Remove(1);
      Assert.False(set.Contains(1));
    }

    [Fact]
    public void Enumeration_PreservesInsertionOrder() {
      ListSet<int> set = new ListSet<int>();
      foreach (int i in new[] { 3, 1, 2 })
        set.Add(i);

      Assert.Equal(new[] { 3, 1, 2 }, new List<int>(set));
    }
  }
}
