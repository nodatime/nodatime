// Copyright 2011 The Noda Time Authors. All rights reserved.
// Use of this source code is governed by the Apache License 2.0,
// as found in the LICENSE.txt file.

using NodaTime.Text;
using NUnit.Framework;
using System;

namespace NodaTime.Test;

public class IntervalTest
{
    private static readonly Instant SampleStart = NodaConstants.UnixEpoch.PlusNanoseconds(-30001);
    private static readonly Instant SampleEnd = NodaConstants.UnixEpoch.PlusNanoseconds(40001);

    [Test]
    public void Construction_Success()
    {
        var interval = new Interval(SampleStart, SampleEnd);
        Assert.AreEqual(SampleStart, interval.Start);
        Assert.AreEqual(SampleEnd, interval.End);
    }

    [Test]
    public void Construction_EqualStartAndEnd()
    {
        var interval = new Interval(SampleStart, SampleStart);
        Assert.AreEqual(SampleStart, interval.Start);
        Assert.AreEqual(SampleStart, interval.End);
        Assert.AreEqual(NodaTime.Duration.Zero, interval.Duration);
    }

    [Test]
    public void Construction_EndBeforeStart()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Interval(SampleEnd, SampleStart));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Interval((Instant?) SampleEnd, (Instant?) SampleStart));
    }

    [Test]
    public void Equals()
    {
        TestHelper.TestEqualsStruct(
            new Interval(SampleStart, SampleEnd),
            new Interval(SampleStart, SampleEnd),
            new Interval(NodaConstants.UnixEpoch, SampleEnd));
        TestHelper.TestEqualsStruct(
            new Interval(null, SampleEnd),
            new Interval(null, SampleEnd),
            new Interval(NodaConstants.UnixEpoch, SampleEnd));
        TestHelper.TestEqualsStruct(
            new Interval(SampleStart, SampleEnd),
            new Interval(SampleStart, SampleEnd),
            new Interval(NodaConstants.UnixEpoch, SampleEnd));
        TestHelper.TestEqualsStruct(
            new Interval(null, null),
            new Interval(null, null),
            new Interval(NodaConstants.UnixEpoch, SampleEnd));
    }

    [Test]
    public void Operators()
    {
        TestHelper.TestOperatorEquality(
            new Interval(SampleStart, SampleEnd),
            new Interval(SampleStart, SampleEnd),
            new Interval(NodaConstants.UnixEpoch, SampleEnd));
    }

    [Test]
    public void Duration()
    {
        var interval = new Interval(SampleStart, SampleEnd);
        Assert.AreEqual(NodaTime.Duration.FromNanoseconds(70002), interval.Duration);
    }

    /// <summary>
    ///   Using the default constructor is equivalent to a zero duration.
    /// </summary>
    [Test]
    public void DefaultConstructor()
    {
        var actual = new Interval();
        Assert.AreEqual(NodaTime.Duration.Zero, actual.Duration);
    }

    [Test]
    public void ToStringUsesExtendedIsoFormat()
    {
        var start = new LocalDateTime(2013, 4, 12, 17, 53, 23).PlusNanoseconds(123456789).InUtc().ToInstant();
        var end = new LocalDateTime(2013, 10, 12, 17, 1, 2, 120).InUtc().ToInstant();
        var value = new Interval(start, end);
        Assert.AreEqual("2013-04-12T17:53:23.123456789Z/2013-10-12T17:01:02.12Z", value.ToString());
    }

    [Test]
    public void ToString_Infinite()
    {
        var value = new Interval(null, null);
        Assert.AreEqual("StartOfTime/EndOfTime", value.ToString());
    }

    [Test]
    public void XmlSerialization()
    {
        var start = new LocalDateTime(2013, 4, 12, 17, 53, 23).PlusNanoseconds(123456789).InUtc().ToInstant();
        var end = new LocalDateTime(2013, 10, 12, 17, 1, 2).InUtc().ToInstant();
        var value = new Interval(start, end);
        TestHelper.AssertXmlRoundtrip(value, "<value start=\"2013-04-12T17:53:23.123456789Z\" end=\"2013-10-12T17:01:02Z\" />");
    }

    [Test]
    public void XmlSerialization_Extremes()
    {
        var value = new Interval(Instant.MinValue, Instant.MaxValue);
        TestHelper.AssertXmlRoundtrip(value, "<value start=\"-9998-01-01T00:00:00Z\" end=\"9999-12-31T23:59:59.999999999Z\" />");
    }

    [Test]
    public void XmlSerialization_ExtraContent()
    {
        var start = new LocalDateTime(2013, 4, 12, 17, 53, 23).PlusNanoseconds(123456789).InUtc().ToInstant();
        var end = new LocalDateTime(2013, 10, 12, 17, 1, 2).InUtc().ToInstant();
        var value = new Interval(start, end);
        TestHelper.AssertParsableXml(value,
            "<value start=\"2013-04-12T17:53:23.123456789Z\" end=\"2013-10-12T17:01:02Z\">Text<child attr=\"value\"/>Text 2</value>");
    }

    [Test]
    public void XmlSerialization_SwapAttributeOrder()
    {
        var start = new LocalDateTime(2013, 4, 12, 17, 53, 23).PlusNanoseconds(123456789).InUtc().ToInstant();
        var end = new LocalDateTime(2013, 10, 12, 17, 1, 2).InUtc().ToInstant();
        var value = new Interval(start, end);
        TestHelper.AssertParsableXml(value, "<value end=\"2013-10-12T17:01:02Z\" start=\"2013-04-12T17:53:23.123456789Z\" />");
    }

    [Test]
    public void XmlSerialization_FromBeginningOfTime()
    {
        var end = new LocalDateTime(2013, 10, 12, 17, 1, 2).InUtc().ToInstant();
        var value = new Interval(null, end);
        TestHelper.AssertXmlRoundtrip(value, "<value end=\"2013-10-12T17:01:02Z\" />");
    }

    [Test]
    public void XmlSerialization_ToEndOfTime()
    {
        var start = new LocalDateTime(2013, 10, 12, 17, 1, 2).InUtc().ToInstant();
        var value = new Interval(start, null);
        TestHelper.AssertXmlRoundtrip(value, "<value start=\"2013-10-12T17:01:02Z\" />");
    }

    [Test]
    public void XmlSerialization_AllOfTime()
    {
        var value = new Interval(null, null);
        TestHelper.AssertXmlRoundtrip(value, "<value />");
    }

    [Test]
    [TestCase("<value start=\"2013-15-12T17:53:23Z\" end=\"2013-11-12T17:53:23Z\"/>",
        typeof(UnparsableValueException), Description = "Invalid month in start")]
    [TestCase("<value start=\"2013-11-12T17:53:23Z\" end=\"2013-15-12T17:53:23Z\"/>",
        typeof(UnparsableValueException), Description = "Invalid month in end")]
    [TestCase("<value start=\"2013-11-12T17:53:23Z\" end=\"2013-11-12T16:53:23Z\"/>",
        typeof(ArgumentOutOfRangeException), Description = "End before start")]
    public void XmlSerialization_Invalid(string xml, Type expectedExceptionType)
    {
        TestHelper.AssertXmlInvalid<Interval>(xml, expectedExceptionType);
    }

    [Test]
    [TestCase("1990-01-01T00:00:00Z", false, Description = "Before interval")]
    [TestCase("2000-01-01T00:00:00Z", true, Description = "Start of interval")]
    [TestCase("2010-01-01T00:00:00Z", true, Description = "Within interval")]
    [TestCase("2020-01-01T00:00:00Z", false, Description = "End instant of interval")]
    [TestCase("2030-01-01T00:00:00Z", false, Description = "After interval")]
    public void Contains(string candidateText, bool expectedResult)
    {
        var start = Instant.FromUtc(2000, 1, 1, 0, 0);
        var end = Instant.FromUtc(2020, 1, 1, 0, 0);
        var interval = new Interval(start, end);
        var candidate = InstantPattern.ExtendedIso.Parse(candidateText).Value;
        Assert.AreEqual(expectedResult, interval.Contains(candidate));
    }

    [Test]
    public void Contains_Infinite()
    {
        var interval = new Interval(null, null);
        Assert.IsTrue(interval.Contains(Instant.MaxValue));
        Assert.IsTrue(interval.Contains(Instant.MinValue));
    }

    [Test]
    public void HasStart()
    {
        Assert.IsTrue(new Interval(Instant.MinValue, null).HasStart);
        Assert.IsFalse(new Interval(null, Instant.MinValue).HasStart);
    }

    [Test]
    public void HasEnd()
    {
        Assert.IsTrue(new Interval(null, Instant.MaxValue).HasEnd);
        Assert.IsFalse(new Interval(Instant.MaxValue, null).HasEnd);
    }

    [Test]
    public void Start()
    {
        Assert.AreEqual(NodaConstants.UnixEpoch, new Interval(NodaConstants.UnixEpoch, null).Start);
        Interval noStart = new Interval(null, NodaConstants.UnixEpoch);
        Assert.Throws<InvalidOperationException>(() => noStart.Start.ToString());
    }

    [Test]
    public void End()
    {
        Assert.AreEqual(NodaConstants.UnixEpoch, new Interval(null, NodaConstants.UnixEpoch).End);
        Interval noEnd = new Interval(NodaConstants.UnixEpoch, null);
        Assert.Throws<InvalidOperationException>(() => noEnd.End.ToString());
    }

    [Test]
    public void Contains_EmptyInterval()
    {
        var instant = NodaConstants.UnixEpoch;
        var interval = new Interval(instant, instant);
        Assert.IsFalse(interval.Contains(instant));
    }

    [Test]
    public void Contains_EmptyInterval_MaxValue()
    {
        var instant = Instant.MaxValue;
        var interval = new Interval(instant, instant);
        // This would have been true under Noda Time 1.x
        Assert.IsFalse(interval.Contains(instant));
    }
    
    [Test]
    [TestCase("2000-01-01T00:00:00Z", "2020-01-01T00:00:00Z", "2020-01-01T00:00:00Z", "2040-01-01T00:00:00Z", ExpectedResult = false, Description = "First interval before second interval")]
    [TestCase("2020-01-01T00:00:00Z", "2040-01-01T00:00:00Z", "2000-01-01T00:00:00Z", "2020-01-01T00:00:00Z", ExpectedResult = false, Description = "First interval after second interval")]
    [TestCase("2000-01-01T00:00:00Z", "2020-01-01T00:00:00Z", "2001-01-01T00:00:00Z", "2019-01-01T00:00:00Z", ExpectedResult = true, Description = "First interval inside second interval")]
    [TestCase("2001-01-01T00:00:00Z", "2019-01-01T00:00:00Z", "2000-01-01T00:00:00Z", "2020-01-01T00:00:00Z", ExpectedResult = true, Description = "First interval outside second interval")]
    [TestCase("2000-01-01T00:00:00Z", "2010-01-01T00:00:00Z", "2005-01-01T00:00:00Z", "2015-01-01T00:00:00Z", ExpectedResult = true, Description = "First interval starts before second interval starts")]
    [TestCase("2005-01-01T00:00:00Z", "2015-01-01T00:00:00Z", "2000-01-01T00:00:00Z", "2010-01-01T00:00:00Z", ExpectedResult = true, Description = "First interval starts after second interval starts")]
    public bool Intersects(string start1Text, string end1Text, string start2Text, string end2Text)
    {
        var start1 = InstantPattern.ExtendedIso.Parse(start1Text).Value;
        var end1 = InstantPattern.ExtendedIso.Parse(end1Text).Value;
        var start2 = InstantPattern.ExtendedIso.Parse(start2Text).Value;
        var end2 = InstantPattern.ExtendedIso.Parse(end2Text).Value;

        var interval1 = new Interval(start1, end1);
        var interval2 = new Interval(start2, end2);

        return interval1.Intersects(interval2);
    }

    [Test]
    [TestCase(2000, 2010, 2005, 2005, Description = "Empty strictly inside")]
    [TestCase(2000, 2010, 2000, 2000, Description = "Empty at start")]
    [TestCase(2000, 2010, 2010, 2010, Description = "Empty at end")]
    [TestCase(2000, 2010, 2020, 2020, Description = "Empty outside")]
    [TestCase(2000, 2000, 2000, 2000, Description = "Empty with itself")]
    public void Intersects_EmptyNeverIntersects(int start1, int end1, int start2, int end2)
    {
        var interval1 = YearInterval(start1, end1);
        var interval2 = YearInterval(start2, end2);
        Assert.IsFalse(interval1.Intersects(interval2));
        Assert.IsFalse(interval2.Intersects(interval1));
        Assert.IsNull(interval1.Intersection(interval2));
    }

    [Test]
    [TestCase(2000, 2010, 2005, 2015, "2005-2010", Description = "Overlapping")]
    [TestCase(2000, 2010, 2003, 2005, "2003-2005", Description = "One encloses the other")]
    [TestCase(2000, 2010, 2000, 2010, "2000-2010", Description = "Equal")]
    [TestCase(2000, 2010, 2000, 2005, "2000-2005", Description = "Shared start")]
    [TestCase(2000, 2010, 2010, 2020, "", Description = "Abutting")]
    [TestCase(2000, 2010, 2015, 2020, "", Description = "Gap")]
    [TestCase(2000, 2010, 2005, 2005, "", Description = "Empty inside")]
    public void Intersection(int start1, int end1, int start2, int end2, string expected)
    {
        var interval1 = YearInterval(start1, end1);
        var interval2 = YearInterval(start2, end2);
        Interval? expectedIntersection = expected.Length == 0 ? null : ParseYearIntervals(expected)[0];
        Assert.AreEqual(expectedIntersection, interval1.Intersection(interval2));
        Assert.AreEqual(expectedIntersection, interval2.Intersection(interval1), "Intersection should be symmetric");
        Assert.AreEqual(interval1.Intersects(interval2), expectedIntersection.HasValue, "Intersection should be non-null exactly when Intersects is true");
    }

    [Test]
    public void Intersection_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        var later = Instant.FromUtc(2010, 1, 1, 0, 0);
        Assert.AreEqual(new Interval(instant, later), new Interval(null, later).Intersection(new Interval(instant, null)));
        Assert.AreEqual(YearInterval(2000, 2010), new Interval(null, null).Intersection(YearInterval(2000, 2010)));
        Assert.AreEqual(new Interval(null, null), new Interval(null, null).Intersection(new Interval(null, null)));
    }

    [Test]
    public void Intersects_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        Assert.IsTrue(new Interval(null, null).Intersects(YearInterval(2000, 2010)));
        Assert.IsFalse(new Interval(null, null).Intersects(new Interval(instant, instant)));
        Assert.IsFalse(new Interval(null, instant).Intersects(new Interval(instant, null)));
    }

    [Test]
    [TestCase(2000, 2010, 2010, 2020, ExpectedResult = true, Description = "End of first is start of second")]
    [TestCase(2010, 2020, 2000, 2010, ExpectedResult = true, Description = "End of second is start of first")]
    [TestCase(2000, 2010, 2011, 2020, ExpectedResult = false, Description = "Gap")]
    [TestCase(2000, 2010, 2005, 2015, ExpectedResult = false, Description = "Overlap")]
    [TestCase(2000, 2010, 2000, 2010, ExpectedResult = false, Description = "Equal non-empty")]
    [TestCase(2000, 2000, 2000, 2000, ExpectedResult = false, Description = "Empty interval does not abut itself")]
    [TestCase(2000, 2010, 2010, 2010, ExpectedResult = true, Description = "Empty interval at end")]
    [TestCase(2000, 2010, 2000, 2000, ExpectedResult = true, Description = "Empty interval at start")]
    [TestCase(2000, 2010, 2005, 2005, ExpectedResult = false, Description = "Empty interval inside")]
    public bool Abuts(int start1, int end1, int start2, int end2)
    {
        var interval1 = YearInterval(start1, end1);
        var interval2 = YearInterval(start2, end2);
        Assert.AreEqual(interval1.Abuts(interval2), interval2.Abuts(interval1), "Abuts should be symmetric");
        return interval1.Abuts(interval2);
    }

    [Test]
    public void Abuts_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        Assert.IsTrue(new Interval(null, instant).Abuts(new Interval(instant, null)));
        Assert.IsFalse(new Interval(null, null).Abuts(new Interval(null, null)));
    }

    [Test]
    [TestCase(2000, 2010, 2005, 2015, 2000, 2015, Description = "Overlap")]
    [TestCase(2000, 2010, 2010, 2020, 2000, 2020, Description = "Abutting")]
    [TestCase(2000, 2020, 2005, 2010, 2000, 2020, Description = "Contained")]
    [TestCase(2000, 2010, 2000, 2010, 2000, 2010, Description = "Equal")]
    [TestCase(2000, 2000, 2000, 2000, 2000, 2000, Description = "Empty with itself")]
    [TestCase(2000, 2010, 2005, 2005, 2000, 2010, Description = "Empty inside")]
    [TestCase(2000, 2010, 2010, 2010, 2000, 2010, Description = "Empty at end")]
    [TestCase(2000, 2010, 2011, 2020, null, null, Description = "Gap")]
    [TestCase(2000, 2010, 2015, 2015, null, null, Description = "Empty outside")]
    public void Union(int start1, int end1, int start2, int end2, int? expectedStart, int? expectedEnd)
    {
        var interval1 = YearInterval(start1, end1);
        var interval2 = YearInterval(start2, end2);
        Interval? expected = expectedStart is null ? null : YearInterval(expectedStart.Value, expectedEnd!.Value);
        Assert.AreEqual(expected, interval1.Union(interval2));
        Assert.AreEqual(expected, interval2.Union(interval1));
    }

    [Test]
    public void Union_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        Assert.AreEqual(new Interval(null, null), new Interval(null, instant).Union(new Interval(instant, null)));
        Assert.IsNull(new Interval(null, instant).Union(new Interval(instant + NodaTime.Duration.Epsilon, null)));
    }

    [Test]
    [TestCase(2000, 2010, 2020, 2030, "2000-2010", Description = "Disjoint, other after")]
    [TestCase(2020, 2030, 2000, 2010, "2020-2030", Description = "Disjoint, other before")]
    [TestCase(2000, 2010, 2010, 2020, "2000-2010", Description = "Abutting")]
    [TestCase(2000, 2010, 2005, 2015, "2000-2005", Description = "Overlap at end")]
    [TestCase(2005, 2015, 2000, 2010, "2010-2015", Description = "Overlap at start")]
    [TestCase(2000, 2020, 2005, 2010, "2000-2005,2010-2020", Description = "Other strictly inside: split in two")]
    [TestCase(2000, 2020, 2000, 2010, "2010-2020", Description = "Other shares start")]
    [TestCase(2000, 2020, 2010, 2020, "2000-2010", Description = "Other shares end")]
    [TestCase(2005, 2010, 2000, 2020, "", Description = "Contained in other")]
    [TestCase(2000, 2010, 2000, 2010, "", Description = "Equal")]
    [TestCase(2000, 2010, 2005, 2005, "2000-2010", Description = "Empty other removes nothing")]
    [TestCase(2005, 2005, 2000, 2010, "", Description = "Empty minus anything")]
    [TestCase(2005, 2005, 2020, 2030, "", Description = "Empty minus disjoint")]
    public void Difference(int start1, int end1, int start2, int end2, string expected)
    {
        var actual = YearInterval(start1, end1).Difference(YearInterval(start2, end2));
        CollectionAssert.AreEqual(ParseYearIntervals(expected), actual);
    }

    [Test]
    [TestCase(2000, 2010, 2020, 2030, "2000-2010,2020-2030", Description = "Disjoint")]
    [TestCase(2000, 2010, 2010, 2020, "2000-2020", Description = "Abutting: merged")]
    [TestCase(2000, 2010, 2005, 2015, "2000-2005,2010-2015", Description = "Overlap")]
    [TestCase(2000, 2020, 2005, 2010, "2000-2005,2010-2020", Description = "Contained")]
    [TestCase(2000, 2020, 2000, 2010, "2010-2020", Description = "Shared start")]
    [TestCase(2000, 2020, 2010, 2020, "2000-2010", Description = "Shared end")]
    [TestCase(2000, 2010, 2000, 2010, "", Description = "Equal")]
    [TestCase(2000, 2010, 2005, 2005, "2000-2010", Description = "Empty inside")]
    [TestCase(2000, 2010, 2020, 2020, "2000-2010", Description = "Empty outside")]
    [TestCase(2005, 2005, 2005, 2005, "", Description = "Both empty")]
    public void SymmetricDifference(int start1, int end1, int start2, int end2, string expected)
    {
        var interval1 = YearInterval(start1, end1);
        var interval2 = YearInterval(start2, end2);
        var expectedIntervals = ParseYearIntervals(expected);
        CollectionAssert.AreEqual(expectedIntervals, interval1.SymmetricDifference(interval2));
        CollectionAssert.AreEqual(expectedIntervals, interval2.SymmetricDifference(interval1), "Should be symmetric");
    }

    [Test]
    public void Difference_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        var all = new Interval(null, null);
        CollectionAssert.AreEqual(
            new[] { new Interval(null, instant), new Interval(instant + NodaTime.Duration.FromDays(1), null) },
            all.Difference(new Interval(instant, instant + NodaTime.Duration.FromDays(1))));
        CollectionAssert.IsEmpty(new Interval(instant, null).Difference(all));
    }

    [Test]
    public void SymmetricDifference_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        CollectionAssert.AreEqual(
            new[] { new Interval(null, instant) },
            new Interval(null, null).SymmetricDifference(new Interval(instant, null)));
    }

    // Interval under test: [2000, 2010)
    // Columns: StartsBefore, StartsAtOrBefore, StartsAfter, StartsAtOrAfter,
    //          EndsBefore, EndsAtOrBefore, EndsAfter, EndsAtOrAfter, IsBefore, IsAfter
    [Test]
    [TestCase(1999, false, false, true, true, false, false, true, true, false, true, Description = "Before start")]
    [TestCase(2000, false, true, false, true, false, false, true, true, false, false, Description = "At start")]
    [TestCase(2005, true, true, false, false, false, false, true, true, false, false, Description = "Inside")]
    [TestCase(2010, true, true, false, false, false, true, false, true, true, false, Description = "At end")]
    [TestCase(2011, true, true, false, false, true, true, false, false, true, false, Description = "After end")]
    public void InstantComparisons(int year,
        bool startsBefore, bool startsAtOrBefore, bool startsAfter, bool startsAtOrAfter,
        bool endsBefore, bool endsAtOrBefore, bool endsAfter, bool endsAtOrAfter,
        bool isBefore, bool isAfter)
    {
        var interval = YearInterval(2000, 2010);
        var instant = Instant.FromUtc(year, 1, 1, 0, 0);
        Assert.AreEqual(startsBefore, interval.StartsBefore(instant), nameof(Interval.StartsBefore));
        Assert.AreEqual(startsAtOrBefore, interval.StartsAtOrBefore(instant), nameof(Interval.StartsAtOrBefore));
        Assert.AreEqual(startsAfter, interval.StartsAfter(instant), nameof(Interval.StartsAfter));
        Assert.AreEqual(startsAtOrAfter, interval.StartsAtOrAfter(instant), nameof(Interval.StartsAtOrAfter));
        Assert.AreEqual(endsBefore, interval.EndsBefore(instant), nameof(Interval.EndsBefore));
        Assert.AreEqual(endsAtOrBefore, interval.EndsAtOrBefore(instant), nameof(Interval.EndsAtOrBefore));
        Assert.AreEqual(endsAfter, interval.EndsAfter(instant), nameof(Interval.EndsAfter));
        Assert.AreEqual(endsAtOrAfter, interval.EndsAtOrAfter(instant), nameof(Interval.EndsAtOrAfter));
        Assert.AreEqual(isBefore, interval.IsBefore(instant), nameof(Interval.IsBefore));
        Assert.AreEqual(isAfter, interval.IsAfter(instant), nameof(Interval.IsAfter));
    }

    [Test]
    public void InstantComparisons_Unbounded()
    {
        var all = new Interval(null, null);
        foreach (var instant in new[] { Instant.MinValue, NodaConstants.UnixEpoch, Instant.MaxValue })
        {
            Assert.IsTrue(all.StartsBefore(instant));
            Assert.IsFalse(all.StartsAtOrAfter(instant));
            Assert.IsTrue(all.EndsAfter(instant));
            Assert.IsFalse(all.EndsAtOrBefore(instant));
            Assert.IsFalse(all.IsBefore(instant));
            Assert.IsFalse(all.IsAfter(instant));
        }
    }

    [Test]
    public void IsBefore_EmptyIntervalAtInstant()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        Assert.IsFalse(new Interval(instant, instant).IsBefore(instant));
    }

    // Columns: IsBefore, IsAfter, Encloses, IsConnected, then expected Span
    [Test]
    [TestCase(2000, 2010, 2020, 2030, true, false, false, false, "2000-2030", Description = "Gap, other after")]
    [TestCase(2020, 2030, 2000, 2010, false, true, false, false, "2000-2030", Description = "Gap, other before")]
    [TestCase(2000, 2010, 2010, 2020, true, false, false, true, "2000-2020", Description = "Abutting, other after")]
    [TestCase(2010, 2020, 2000, 2010, false, true, false, true, "2000-2020", Description = "Abutting, other before")]
    [TestCase(2000, 2010, 2005, 2015, false, false, false, true, "2000-2015", Description = "Overlap")]
    [TestCase(2000, 2020, 2005, 2010, false, false, true, true, "2000-2020", Description = "Other inside")]
    [TestCase(2005, 2010, 2000, 2020, false, false, false, true, "2000-2020", Description = "Other outside")]
    [TestCase(2000, 2010, 2000, 2010, false, false, true, true, "2000-2010", Description = "Equal")]
    [TestCase(2000, 2000, 2000, 2000, false, false, true, true, "2000-2000", Description = "Equal empty")]
    [TestCase(2000, 2010, 2010, 2010, true, false, true, true, "2000-2010", Description = "Empty at end")]
    [TestCase(2000, 2010, 2005, 2005, false, false, true, true, "2000-2010", Description = "Empty inside")]
    public void IntervalRelations(int start1, int end1, int start2, int end2,
        bool isBefore, bool isAfter, bool encloses, bool isConnected, string span)
    {
        var interval1 = YearInterval(start1, end1);
        var interval2 = YearInterval(start2, end2);
        Assert.AreEqual(isBefore, interval1.IsBefore(interval2), nameof(Interval.IsBefore));
        Assert.AreEqual(isAfter, interval1.IsAfter(interval2), nameof(Interval.IsAfter));
        Assert.AreEqual(isBefore, interval2.IsAfter(interval1), "IsBefore should mirror IsAfter");
        Assert.AreEqual(encloses, interval1.Encloses(interval2), nameof(Interval.Encloses));
        Assert.AreEqual(isConnected, interval1.IsConnected(interval2), nameof(Interval.IsConnected));
        Assert.AreEqual(isConnected, interval2.IsConnected(interval1), "IsConnected should be symmetric");
        Assert.AreEqual(isConnected, interval1.Union(interval2).HasValue, "Union should be non-null exactly when connected");
        var expectedSpan = ParseYearIntervals(span)[0];
        Assert.AreEqual(expectedSpan, interval1.Span(interval2), nameof(Interval.Span));
        Assert.AreEqual(expectedSpan, interval2.Span(interval1), "Span should be symmetric");
    }

    [Test]
    public void IntervalRelations_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        var all = new Interval(null, null);
        var before = new Interval(null, instant);
        var after = new Interval(instant, null);
        Assert.IsTrue(all.Encloses(before));
        Assert.IsTrue(all.Encloses(all));
        Assert.IsFalse(before.Encloses(all));
        Assert.IsTrue(before.IsBefore(after));
        Assert.IsTrue(after.IsAfter(before));
        Assert.IsTrue(before.IsConnected(after));
        Assert.AreEqual(all, before.Span(after));
    }

    [Test]
    public void IsConnected_EmptyIntervalAndIntervalStartingEpsilonAfter()
    {
        var instant = Instant.FromUtc(2010, 1, 1, 0, 0);
        var empty = new Interval(instant, instant);
        var afterInstant = new Interval(instant + NodaTime.Duration.Epsilon, Instant.FromUtc(2015, 1, 1, 0, 0));
        Assert.IsFalse(empty.IsConnected(afterInstant));
        Assert.IsNull(empty.Union(afterInstant));
        Assert.AreEqual(new Interval(instant, instant + NodaTime.Duration.Epsilon), empty.Gap(afterInstant));
    }

    [Test]
    public void IsEmpty()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        Assert.IsTrue(new Interval(instant, instant).IsEmpty);
        Assert.IsFalse(YearInterval(2000, 2010).IsEmpty);
        Assert.IsFalse(new Interval(null, instant).IsEmpty);
        Assert.IsFalse(new Interval(instant, null).IsEmpty);
        Assert.IsFalse(new Interval(null, null).IsEmpty);
        // Unbounded sentinels lie outside the valid instant range, so these are never empty.
        Assert.IsFalse(new Interval(null, Instant.MinValue).IsEmpty);
        Assert.IsFalse(new Interval(Instant.MaxValue, null).IsEmpty);
    }

    [Test]
    public void WithStart()
    {
        var interval = YearInterval(2000, 2010);
        Assert.AreEqual(YearInterval(2005, 2010), interval.WithStart(Instant.FromUtc(2005, 1, 1, 0, 0)));
        Assert.AreEqual(YearInterval(2010, 2010), interval.WithStart(Instant.FromUtc(2010, 1, 1, 0, 0)));
        Assert.AreEqual(new Interval(null, Instant.FromUtc(2010, 1, 1, 0, 0)), interval.WithStart(null));
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => interval.WithStart(Instant.FromUtc(2011, 1, 1, 0, 0)));
        Assert.AreEqual("start", exception!.ParamName);
    }

    [Test]
    public void WithEnd()
    {
        var interval = YearInterval(2000, 2010);
        Assert.AreEqual(YearInterval(2000, 2005), interval.WithEnd(Instant.FromUtc(2005, 1, 1, 0, 0)));
        Assert.AreEqual(YearInterval(2000, 2000), interval.WithEnd(Instant.FromUtc(2000, 1, 1, 0, 0)));
        Assert.AreEqual(new Interval(Instant.FromUtc(2000, 1, 1, 0, 0), null), interval.WithEnd(null));
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => interval.WithEnd(Instant.FromUtc(1999, 1, 1, 0, 0)));
        Assert.AreEqual("end", exception!.ParamName);
    }

    [Test]
    [TestCase(2000, 2010, 2015, 2020, "2010-2015", Description = "Gap, other after")]
    [TestCase(2015, 2020, 2000, 2010, "2010-2015", Description = "Gap, other before")]
    [TestCase(2000, 2010, 2015, 2015, "2010-2015", Description = "Gap to empty interval")]
    [TestCase(2000, 2010, 2010, 2020, "", Description = "Abutting")]
    [TestCase(2000, 2010, 2005, 2015, "", Description = "Overlap")]
    [TestCase(2000, 2020, 2005, 2010, "", Description = "Contained")]
    [TestCase(2000, 2010, 2000, 2010, "", Description = "Equal")]
    [TestCase(2000, 2000, 2000, 2000, "", Description = "Equal empty")]
    [TestCase(2000, 2010, 2005, 2005, "", Description = "Empty inside")]
    public void Gap(int start1, int end1, int start2, int end2, string expected)
    {
        var interval1 = YearInterval(start1, end1);
        var interval2 = YearInterval(start2, end2);
        Interval? expectedGap = expected.Length == 0 ? null : ParseYearIntervals(expected)[0];
        Assert.AreEqual(expectedGap, interval1.Gap(interval2));
        Assert.AreEqual(expectedGap, interval2.Gap(interval1), "Gap should be symmetric");
        Assert.AreNotEqual(interval1.Gap(interval2).HasValue, interval1.Union(interval2).HasValue,
            "Exactly one of Gap and Union should be non-null");
    }

    [Test]
    public void Gap_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        var later = Instant.FromUtc(2010, 1, 1, 0, 0);
        Assert.AreEqual(new Interval(instant, later), new Interval(null, instant).Gap(new Interval(later, null)));
        Assert.IsNull(new Interval(null, null).Gap(YearInterval(2000, 2010)));
    }

    [Test]
    [TestCase(2000, 2010, 2005, 2015, ExpectedResult = true, Description = "Earlier end")]
    [TestCase(2000, 2010, 2005, 2010, ExpectedResult = true, Description = "Same end")]
    [TestCase(1990, 2010, 2000, 2010, ExpectedResult = true, Description = "Earlier start, same end")]
    [TestCase(2000, 2010, 2003, 2005, ExpectedResult = false, Description = "Later end")]
    [TestCase(2000, 2010, 2015, 2020, ExpectedResult = true, Description = "Gap, other after")]
    [TestCase(2015, 2020, 2000, 2010, ExpectedResult = false, Description = "Gap, other before")]
    [TestCase(2010, 2010, 2000, 2010, ExpectedResult = true, Description = "Empty at other's end")]
    [TestCase(2000, 2010, 2010, 2010, ExpectedResult = true, Description = "Other empty at this end")]
    public bool EndsAtOrBefore_Interval(int start1, int end1, int start2, int end2) =>
        YearInterval(start1, end1).EndsAtOrBefore(YearInterval(start2, end2));

    [Test]
    [TestCase(2005, 2015, 2000, 2010, ExpectedResult = true, Description = "Later start")]
    [TestCase(2000, 2005, 2000, 2010, ExpectedResult = true, Description = "Same start")]
    [TestCase(2000, 2020, 2000, 2010, ExpectedResult = true, Description = "Same start, later end")]
    [TestCase(2000, 2010, 2003, 2005, ExpectedResult = false, Description = "Earlier start")]
    [TestCase(2015, 2020, 2000, 2010, ExpectedResult = true, Description = "Gap, other before")]
    [TestCase(2000, 2010, 2015, 2020, ExpectedResult = false, Description = "Gap, other after")]
    [TestCase(2000, 2000, 2000, 2010, ExpectedResult = true, Description = "Empty at other's start")]
    public bool StartsAtOrAfter_Interval(int start1, int end1, int start2, int end2) =>
        YearInterval(start1, end1).StartsAtOrAfter(YearInterval(start2, end2));

    [Test]
    public void EndsAtOrBeforeAndStartsAtOrAfter_Unbounded()
    {
        var instant = Instant.FromUtc(2000, 1, 1, 0, 0);
        var bounded = YearInterval(2000, 2010);
        var toEndOfTime = new Interval(instant, null);
        var fromStartOfTime = new Interval(null, instant);
        var all = new Interval(null, null);

        Assert.IsTrue(bounded.EndsAtOrBefore(toEndOfTime));
        Assert.IsFalse(toEndOfTime.EndsAtOrBefore(bounded));
        Assert.IsTrue(toEndOfTime.EndsAtOrBefore(all));
        Assert.IsTrue(all.EndsAtOrBefore(all));

        Assert.IsTrue(bounded.StartsAtOrAfter(fromStartOfTime));
        Assert.IsFalse(fromStartOfTime.StartsAtOrAfter(bounded));
        Assert.IsTrue(fromStartOfTime.StartsAtOrAfter(all));
        Assert.IsTrue(all.StartsAtOrAfter(all));
    }

    private static Interval YearInterval(int startYear, int endYear) =>
        new Interval(Instant.FromUtc(startYear, 1, 1, 0, 0), Instant.FromUtc(endYear, 1, 1, 0, 0));

    // Parses "2000-2005,2010-2020" into year intervals; "" means none.
    private static Interval[] ParseYearIntervals(string text) =>
        text.Length == 0
            ? new Interval[0]
            : Array.ConvertAll(text.Split(','), part =>
            {
                var years = part.Split('-');
                return YearInterval(int.Parse(years[0]), int.Parse(years[1]));
            });

    [Test]
    public void Deconstruction()
    {
        var start = new Instant();
        var end = start.PlusTicks(1_000_000);
        var value = new Interval(start, end);

        (Instant? actualStart, Instant? actualEnd) = value;

        Assert.Multiple(() =>
        {
            Assert.AreEqual(start, actualStart);
            Assert.AreEqual(end, actualEnd);
        });
    }

    [Test]
    public void Deconstruction_IntervalWithoutStart()
    {
        Instant? start = null;
        var end = new Instant(1500, 1_000_000);
        var value = new Interval(start, end);

        (Instant? actualStart, Instant? actualEnd) = value;

        Assert.Multiple(() =>
        {
            Assert.AreEqual(start, actualStart);
            Assert.AreEqual(end, actualEnd);
        });
    }

    [Test]
    public void Deconstruction_IntervalWithoutEnd()
    {
        var start = new Instant(1500, 1_000_000);
        Instant? end = null;
        var value = new Interval(start, end);

        (Instant? actualStart, Instant? actualEnd) = value;

        Assert.Multiple(() =>
        {
            Assert.AreEqual(start, actualStart);
            Assert.AreEqual(end, actualEnd);
        });
    }
}
