// Copyright 2010 The Noda Time Authors. All rights reserved.
// Use of this source code is governed by the Apache License 2.0,
// as found in the LICENSE.txt file.

using NodaTime.TimeZones;
using NUnit.Framework;
using System.Globalization;

namespace NodaTime.Demo;

public class TimeZoneDemo
{
    [Test]
    public void EarlyParis()
    {
        // Yes, in 1900 Paris did (according to TZDB) have a UTC offset of 9 minutes, 21 seconds.
        DateTimeZone paris = DateTimeZoneProviders.Tzdb["Europe/Paris"];
        Offset offset = Snippet.For(paris.GetUtcOffset(Instant.FromUtc(1900, 1, 1, 0, 0)));
        Assert.AreEqual("+00:09:21", offset.ToString("G", CultureInfo.InvariantCulture));
    }

    [Test]
    public void BritishDoubleSummerTime()
    {
        DateTimeZone london = DateTimeZoneProviders.Tzdb["Europe/London"];
        Offset offset = london.GetUtcOffset(Instant.FromUtc(1942, 7, 1, 0, 0));
        Assert.AreEqual("+02", offset.ToString());
    }

    [Test]
    public void MapLocalAcrossClockChanges()
    {
        DateTimeZone london = DateTimeZoneProviders.Tzdb["Europe/London"];

        // When the clocks go back, the same reading on the clock identifies two different instants.
        ZoneLocalMapping repeated = Snippet.For(london.MapLocal(new LocalDateTime(2024, 10, 27, 1, 30)));
        Assert.AreEqual(2, repeated.Count);
        Assert.AreEqual(Instant.FromUtc(2024, 10, 27, 0, 30), repeated.First().ToInstant());
        Assert.AreEqual(Instant.FromUtc(2024, 10, 27, 1, 30), repeated.Last().ToInstant());

        // When the clocks go forward, there is no instant for 01:30 on that date.
        ZoneLocalMapping skipped = london.MapLocal(new LocalDateTime(2024, 3, 31, 1, 30));
        Assert.AreEqual(0, skipped.Count);

        // The next day, 01:30 occurs just once, with the summer offset.
        ZoneLocalMapping unique = london.MapLocal(new LocalDateTime(2024, 4, 1, 1, 30));
        Assert.AreEqual(1, unique.Count);
        Assert.AreEqual(Instant.FromUtc(2024, 4, 1, 0, 30), unique.Single().ToInstant());
    }

    [Test]
    public void ZoneInterval()
    {
        DateTimeZone london = DateTimeZoneProviders.Tzdb["Europe/London"];
        ZoneInterval interval = Snippet.For(london.GetZoneInterval(Instant.FromUtc(2010, 6, 19, 0, 0)));
        Assert.AreEqual("BST", interval.Name);
        Assert.AreEqual(Instant.FromUtc(2010, 3, 28, 1, 0), interval.Start);
        Assert.AreEqual(Instant.FromUtc(2010, 10, 31, 1, 0), interval.End);
        Assert.AreEqual(Offset.FromHours(1), interval.WallOffset);
        Assert.AreEqual(Offset.FromHours(1), interval.Savings);
    }
}