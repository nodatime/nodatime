// Copyright 2009 The Noda Time Authors. All rights reserved.
// Use of this source code is governed by the Apache License 2.0,
// as found in the LICENSE.txt file.

using NodaTime.Text;
using NodaTime.Utility;
using System;
using System.Diagnostics.Contracts;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using static System.FormattableString;

namespace NodaTime;

/// <summary>
/// An interval between two instants in time (start and end).
/// </summary>
/// <remarks>
/// <para>
/// Equality is defined in a component-wise fashion: two intervals are considered equal if their start instants are
/// equal to each other and their end instants are equal to each other. Ordering between intervals is not defined.
/// </para>
/// <para>
/// The interval includes the start instant and excludes the end instant. However, an interval
/// may be missing its start or end, in which case the interval is deemed to be infinite in that
/// direction.
/// </para>
/// <para>
/// The end may equal the start (resulting in an empty interval), but will not be before the start.
/// </para>
/// <para>The default value of this type is an empty interval with a start and end of
/// <see cref="NodaConstants.UnixEpoch"/>.</para>
/// </remarks>
/// <threadsafety>This type is an immutable value type. See the thread safety section of the user guide for more information.</threadsafety>
[XmlSchemaProvider(nameof(AddSchema))]
public readonly struct Interval : IEquatable<Interval>, IXmlSerializable
#if NET8_0_OR_GREATER
    , IEqualityOperators<Interval, Interval, bool>
#endif
{
    /// <summary>The start of the interval.</summary>
    private readonly Instant start;

    /// <summary>The end of the interval. This will never be earlier than the start.</summary>
    private readonly Instant end;

    /// <summary>
    /// Initializes a new instance of the <see cref="Interval"/> struct.
    /// The interval includes the <paramref name="start"/> instant and excludes the
    /// <paramref name="end"/> instant. The end may equal the start (resulting in an empty interval), but must not be before the start.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="end"/> is earlier than <paramref name="start"/>.</exception>
    /// <param name="start">The start <see cref="Instant"/>.</param>
    /// <param name="end">The end <see cref="Instant"/>.</param>
    public Interval(Instant start, Instant end)
    {
        if (end < start)
        {
            throw new ArgumentOutOfRangeException(nameof(end), "The end parameter must be equal to or later than the start parameter");
        }
        this.start = start;
        this.end = end;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Interval"/> struct from two nullable <see cref="Instant"/>
    /// values.
    /// </summary>
    /// <remarks>
    /// If the start is null, the interval is deemed to stretch to the start of time. If the end is null,
    /// the interval is deemed to stretch to the end of time.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="end"/> is earlier than <paramref name="start"/>,
    /// if they are both non-null.</exception>
    /// <param name="start">The start <see cref="Instant"/> or null.</param>
    /// <param name="end">The end <see cref="Instant"/> or null.</param>
    public Interval(Instant? start, Instant? end)
    {
        this.start = start ?? Instant.BeforeMinValue;
        this.end = end ?? Instant.AfterMaxValue;
        if (end < start)
        {
            throw new ArgumentOutOfRangeException(nameof(end), "The end parameter must be equal to or later than the start parameter");
        }
    }

    /// <summary>
    /// Gets the start instant - the inclusive lower bound of the interval.
    /// </summary>
    /// <remarks>
    /// This will never be later than <see cref="End"/>, though it may be equal to it.
    /// </remarks>
    /// <value>The start <see cref="Instant"/>.</value>
    /// <exception cref="InvalidOperationException">The interval extends to the start of time.</exception>
    /// <seealso cref="HasStart"/>
    public Instant Start
    {
        get
        {
            Preconditions.CheckState(start.IsValid, "Interval extends to start of time");
            return start;
        }
    }

    /// <summary>
    /// Returns <c>true</c> if this interval has a fixed start point, or <c>false</c> if it
    /// extends to the start of time.
    /// </summary>
    /// <value><c>true</c> if this interval has a fixed start point, or <c>false</c> if it
    /// extends to the start of time.</value>
    public bool HasStart => start.IsValid;

    /// <summary>
    /// Gets the end instant - the exclusive upper bound of the interval.
    /// </summary>
    /// <value>The end <see cref="Instant"/>.</value>
    /// <exception cref="InvalidOperationException">The interval extends to the end of time.</exception>
    /// <seealso cref="HasEnd"/>
    public Instant End
    {
        get
        {
            Preconditions.CheckState(end.IsValid, "Interval extends to end of time");
            return end;
        }
    }

    /// <summary>
    /// Returns the raw end value of the interval: a normal instant or <see cref="Instant.AfterMaxValue"/>.
    /// This value should never be exposed.
    /// </summary>
    internal Instant RawEnd => end;

    /// <summary>
    /// Returns <c>true</c> if this interval has a fixed end point, or <c>false</c> if it
    /// extends to the end of time.
    /// </summary>
    /// <value><c>true</c> if this interval has a fixed end point, or <c>false</c> if it
    /// extends to the end of time.</value>
    public bool HasEnd => end.IsValid;

    /// <summary>
    /// Returns the duration of the interval.
    /// </summary>
    /// <remarks>
    /// This will always be a non-negative duration, though it may be zero.
    /// </remarks>
    /// <value>The duration of the interval.</value>
    /// <exception cref="InvalidOperationException">The interval extends to the start or end of time.</exception>
    public Duration Duration => End - Start;

    /// <summary>
    /// Returns <c>true</c> if this interval is empty, i.e. its start and end are equal.
    /// </summary>
    /// <value><c>true</c> if this interval is empty; <c>false</c> otherwise.</value>
    /// <remarks>
    /// An empty interval contains no instants. An interval that extends to the start or end of time is never empty.
    /// </remarks>
    public bool IsEmpty => start == end;

    /// <summary>
    /// Creates a new interval with the same end as this one, but with the specified start.
    /// </summary>
    /// <param name="start">The new start, or null for an interval extending to the start of time.</param>
    /// <returns>A new interval with the given start and this interval's end.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="start"/> is later than this interval's end.</exception>
    [Pure]
    public Interval WithStart(Instant? start)
    {
        var newStart = start ?? Instant.BeforeMinValue;
        if (newStart > end)
        {
            throw new ArgumentOutOfRangeException(nameof(start), "The start parameter must be equal to or earlier than the end of the interval");
        }
        return new Interval(newStart, end);
    }

    /// <summary>
    /// Creates a new interval with the same start as this one, but with the specified end.
    /// </summary>
    /// <param name="end">The new end, or null for an interval extending to the end of time.</param>
    /// <returns>A new interval with this interval's start and the given end.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="end"/> is earlier than this interval's start.</exception>
    [Pure]
    public Interval WithEnd(Instant? end)
    {
        var newEnd = end ?? Instant.AfterMaxValue;
        if (newEnd < start)
        {
            throw new ArgumentOutOfRangeException(nameof(end), "The end parameter must be equal to or later than the start of the interval");
        }
        return new Interval(start, newEnd);
    }

    /// <summary>
    /// Returns whether or not this interval contains the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if this interval contains the given instant; false otherwise.</returns>
    [Pure]
    public bool Contains(Instant instant) => instant >= start && instant < end;

    /// <summary>
    /// Returns whether or not this interval starts before the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the start of this interval is earlier than <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool StartsBefore(Instant instant) => start < instant;

    /// <summary>
    /// Returns whether or not this interval starts at or before the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the start of this interval is earlier than or equal to <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool StartsAtOrBefore(Instant instant) => start <= instant;

    /// <summary>
    /// Returns whether or not this interval starts after the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the start of this interval is later than <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool StartsAfter(Instant instant) => start > instant;

    /// <summary>
    /// Returns whether or not this interval starts at or after the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the start of this interval is later than or equal to <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool StartsAtOrAfter(Instant instant) => start >= instant;

    /// <summary>
    /// Returns whether or not this interval ends before the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the (exclusive) end of this interval is earlier than <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool EndsBefore(Instant instant) => end < instant;

    /// <summary>
    /// Returns whether or not this interval ends at or before the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the (exclusive) end of this interval is earlier than or equal to <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool EndsAtOrBefore(Instant instant) => end <= instant;

    /// <summary>
    /// Returns whether or not this interval ends after the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the (exclusive) end of this interval is later than <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool EndsAfter(Instant instant) => end > instant;

    /// <summary>
    /// Returns whether or not this interval ends at or after the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if the (exclusive) end of this interval is later than or equal to <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool EndsAtOrAfter(Instant instant) => end >= instant;

    /// <summary>
    /// Returns whether or not this interval is entirely before the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if this interval ends at or before <paramref name="instant"/> and starts before it; false otherwise.</returns>
    /// <remarks>
    /// An empty interval at <paramref name="instant"/> is not before it.
    /// </remarks>
    [Pure]
    public bool IsBefore(Instant instant) => end <= instant && start < instant;

    /// <summary>
    /// Returns whether or not this interval is entirely after the given instant.
    /// </summary>
    /// <param name="instant">Instant to test.</param>
    /// <returns>True if this interval starts after <paramref name="instant"/>; false otherwise.</returns>
    [Pure]
    public bool IsAfter(Instant instant) => start > instant;

    /// <summary>
    /// Returns whether or not this interval is entirely before the given interval.
    /// </summary>
    /// <param name="interval">Interval to test.</param>
    /// <returns>True if this interval ends at or before the start of <paramref name="interval"/>; false otherwise.</returns>
    /// <remarks>Abutting intervals count as before. An empty interval is not before itself.</remarks>
    [Pure]
    public bool IsBefore(Interval interval) => end <= interval.start && !Equals(interval);

    /// <summary>
    /// Returns whether or not this interval is entirely after the given interval.
    /// </summary>
    /// <param name="interval">Interval to test.</param>
    /// <returns>True if this interval starts at or after the end of <paramref name="interval"/>; false otherwise.</returns>
    /// <remarks>Abutting intervals count as after. An empty interval is not after itself.</remarks>
    [Pure]
    public bool IsAfter(Interval interval) => start >= interval.end && !Equals(interval);

    /// <summary>
    /// Returns whether or not this interval ends at or before the end of the given interval,
    /// i.e. it does not extend later than the given interval.
    /// </summary>
    /// <param name="interval">Interval to compare with.</param>
    /// <returns>True if the end of this interval is at or before the end of <paramref name="interval"/>; false otherwise.</returns>
    /// <remarks>
    /// <para>
    /// This compares the ends of the two intervals only; their starts make no difference.
    /// An interval that extends to the end of time ends after every interval that doesn't.
    /// </para>
    /// <para>
    /// An empty interval is compared by its position, like any other interval.
    /// </para>
    /// </remarks>
    [Pure]
    public bool EndsAtOrBefore(Interval interval) => end <= interval.end;

    /// <summary>
    /// Returns whether or not this interval starts at or after the start of the given interval,
    /// i.e. it does not extend earlier than the given interval.
    /// </summary>
    /// <param name="interval">Interval to compare with.</param>
    /// <returns>True if the start of this interval is at or after the start of <paramref name="interval"/>; false otherwise.</returns>
    /// <remarks>
    /// <para>
    /// This compares the starts of the two intervals only; their ends make no difference.
    /// An interval that extends to the start of time starts before every interval that doesn't.
    /// </para>
    /// <para>
    /// An empty interval is compared by its position, like any other interval.
    /// </para>
    /// </remarks>
    [Pure]
    public bool StartsAtOrAfter(Interval interval) => start >= interval.start;

    /// <summary>
    /// Returns whether or not this interval encloses the given interval,
    /// i.e. the given interval's bounds are both within the bounds of this one.
    /// </summary>
    /// <param name="interval">Interval to test.</param>
    /// <returns>True if this interval encloses <paramref name="interval"/>; false otherwise.</returns>
    /// <remarks>
    /// <para>
    /// One interval encloses another when the other lies entirely within it:
    /// it starts no earlier and ends no later. Every interval encloses itself.
    /// </para>
    /// <para>
    /// An empty interval is treated as a point in time, so it is enclosed by
    /// any interval it lies within, including one that ends exactly where it is.
    /// </para>
    /// </remarks>
    [Pure]
    public bool Encloses(Interval interval) => start <= interval.start && interval.end <= end;

    /// <summary>
    /// Returns whether or not there is no gap between this interval and the given interval,
    /// so that <see cref="Union"/> returns a non-null value.
    /// </summary>
    /// <param name="interval">Interval to test.</param>
    /// <returns>True if there is no gap between this interval and <paramref name="interval"/>; false otherwise.</returns>
    /// <remarks>
    /// <para>
    /// Two intervals are connected when there is no gap between them: they overlap, or one ends where the other starts.
    /// Connected intervals can be joined into a single interval with <see cref="Union"/>.
    /// </para>
    /// <para>
    /// An empty interval is treated as a point in time: it is connected to an interval it lies within or touches,
    /// but not to one with a gap between them.
    /// </para>
    /// </remarks>
    [Pure]
    public bool IsConnected(Interval interval) => start <= interval.end && interval.start <= end;

    /// <summary>
    /// Returns the smallest interval enclosing both this interval and the given interval, including any gap between them.
    /// </summary>
    /// <param name="interval">Interval to span with.</param>
    /// <returns>The smallest interval that encloses both intervals.</returns>
    /// <remarks>
    /// The span is the smallest interval covering both intervals: from the earlier start to the later end.
    /// Unlike <see cref="Union"/>, this always returns an interval, filling any gap between the two.
    /// </remarks>
    [Pure]
    public Interval Span(Interval interval) =>
        new(Instant.Min(start, interval.start), Instant.Max(end, interval.end));
    
    /// <summary>
    /// Returns whether or not this interval intersects with the given interval.
    /// </summary>
    /// <param name="interval">Interval to test.</param>
    /// <returns>True if this interval intersects with the given interval; false otherwise.</returns>
    /// <remarks>
    /// <para>
    /// Two intervals intersect when they overlap: at least one instant is in both of them.
    /// </para>
    /// <para>
    /// Examples:
    /// <list type="bullet">
    /// <item><description>Overlapping: <c>[2000, 2010)</c> intersects <c>[2005, 2015)</c>.</description></item>
    /// <item><description>One encloses the other: <c>[2000, 2010)</c> intersects <c>[2003, 2005)</c>.</description></item>
    /// <item><description>Abutting: <c>[2000, 2010)</c> does not intersect <c>[2010, 2020)</c>, because the end of an interval is not part of it.</description></item>
    /// <item><description>Separated by a gap: <c>[2000, 2010)</c> does not intersect <c>[2015, 2020)</c>.</description></item>
    /// <item><description>Equal: <c>[2000, 2010)</c> intersects <c>[2000, 2010)</c>.</description></item>
    /// <item><description>Empty: an empty interval contains no instants, so it never intersects anything. <c>[2000, 2010)</c> does not intersect <c>[2005, 2005)</c>, and <c>[2005, 2005)</c> does not intersect itself. To treat an empty interval as intersecting an equal one, use <c>a == b || a.Intersects(b)</c>.</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    [Pure]
    public bool Intersects(Interval interval) =>
        !IsEmpty && !interval.IsEmpty && interval.start < end && interval.end > start;
    
    /// <summary>
    /// Returns whether or not this interval abuts the given interval, i.e. the end of one is the start of the other.
    /// </summary>
    /// <param name="interval">Interval to test.</param>
    /// <returns>True if this interval abuts the given interval; false otherwise.</returns>
    /// <remarks>
    /// An empty interval does not abut itself i.e. <c>empty.Abuts(empty)</c> is false.
    /// </remarks>
    [Pure]
    public bool Abuts(Interval interval) => (interval.start == end) ^ (interval.end == start);
    
    /// <summary>
    /// Returns the intersection of this interval with the given interval, or null if they do not intersect.
    /// </summary>
    /// <param name="interval">Interval to intersect with.</param>
    /// <returns>The intersection of this interval with the given interval, or null if they do not intersect.</returns>
    /// <remarks>
    /// <para>
    /// The intersection is the part two intervals have in common: every instant that is in both of them.
    /// It runs from the later of the two starts to the earlier of the two ends.
    /// </para>
    /// <para>
    /// If either interval is empty, the result is null, so this method never returns an empty interval.
    /// It returns an interval exactly when <see cref="Intersects"/> returns true.
    /// </para>
    /// <para>
    /// Examples:
    /// <list type="bullet">
    /// <item><description>Overlapping: the shared part. For example, the intersection of <c>[2000, 2010)</c> and <c>[2005, 2015)</c> is <c>[2005, 2010)</c>.</description></item>
    /// <item><description>One encloses the other: the inner interval. For example, the intersection of <c>[2000, 2010)</c> and <c>[2003, 2005)</c> is <c>[2003, 2005)</c>.</description></item>
    /// <item><description>Abutting: null, as no instant is in both. For example, <c>[2000, 2010)</c> and <c>[2010, 2020)</c>.</description></item>
    /// <item><description>Separated by a gap: null. For example, <c>[2000, 2010)</c> and <c>[2015, 2020)</c>.</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    [Pure]
    public Interval? Intersection(Interval interval)
    {
        var newStart = Instant.Max(start, interval.start);
        var newEnd = Instant.Min(end, interval.end);
        if (newStart >= newEnd)
        {
            return null;
        }
        return new Interval(newStart, newEnd);
    }
    
    /// <summary>
    /// Returns the union of this interval with the given interval, or null if there is a gap between them.
    /// </summary>
    /// <param name="interval">Interval to union with.</param>
    /// <returns>The union of this interval with the given interval, or null if there is a gap between them.</returns>
    /// <remarks>
    /// <para>
    /// The union is the two intervals joined together: every instant that is in either of them.
    /// It runs from the earlier of the two starts to the later of the two ends, so it only exists as a single
    /// interval when there is no gap between them (see <see cref="IsConnected"/>).
    /// </para>
    /// <para>
    /// Examples:
    /// <list type="bullet">
    /// <item><description>Overlapping: both combined. For example, the union of <c>[2000, 2010)</c> and <c>[2005, 2015)</c> is <c>[2000, 2015)</c>.</description></item>
    /// <item><description>One encloses the other: the outer interval. For example, the union of <c>[2000, 2010)</c> and <c>[2003, 2005)</c> is <c>[2000, 2010)</c>.</description></item>
    /// <item><description>Abutting: both joined. For example, the union of <c>[2000, 2010)</c> and <c>[2010, 2020)</c> is <c>[2000, 2020)</c>.</description></item>
    /// <item><description>Separated by a gap: null. For example, <c>[2000, 2010)</c> and <c>[2015, 2020)</c>.</description></item>
    /// <item><description>Empty interval inside or at either end: the other interval. For example, the union of <c>[2000, 2010)</c> and <c>[2005, 2005)</c> is <c>[2000, 2010)</c>.</description></item>
    /// <item><description>Empty interval after a gap: null. For example, <c>[2000, 2010)</c> and <c>[2015, 2015)</c>.</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    [Pure]
    public Interval? Union(Interval interval) => IsConnected(interval) ? Span(interval) : null;

    /// <summary>
    /// Returns the gap between this interval and the given interval, or null if there is no gap between them.
    /// </summary>
    /// <param name="interval">Interval to find the gap to.</param>
    /// <returns>
    /// The interval from the end of the earlier interval to the start of the later one,
    /// or null if there is no gap between them.
    /// </returns>
    /// <remarks>
    /// For any two intervals, exactly one of this method and <see cref="Union"/> returns null:
    /// either there is a gap between them, or they can be joined into one interval.
    /// </remarks>
    [Pure]
    public Interval? Gap(Interval interval)
    {
        if (end < interval.start)
        {
            return new Interval(end, interval.start);
        }
        if (interval.end < start)
        {
            return new Interval(interval.end, start);
        }
        return null;
    }

    /// <summary>
    /// Returns the instants in this interval that are not in the given interval,
    /// as zero, one or two non-empty intervals in ascending order.
    /// </summary>
    /// <param name="interval">Interval to subtract.</param>
    /// <returns>The non-empty parts of this interval not covered by <paramref name="interval"/>.</returns>
    /// <remarks>
    /// <para>
    /// The difference is what is left of this interval after cutting out every instant that is also in
    /// <paramref name="interval"/>. Cutting a piece out of the middle leaves two intervals, so the number of
    /// intervals returned depends on how the two overlap.
    /// </para>
    /// <para>
    /// Empty intervals contain no instants. If <paramref name="interval"/> is empty, nothing is removed, so the
    /// result is this interval. If this interval is empty, there is nothing to keep, so the result is an empty
    /// array rather than an array containing this empty interval.
    /// </para>
    /// <para>
    /// Examples:
    /// <list type="bullet">
    /// <item><description>No overlap, including abutting: one interval, equal to this one. For example, <c>[2000, 2010)</c> minus <c>[2010, 2020)</c> is <c>[2000, 2010)</c>.</description></item>
    /// <item><description>Overlaps one end: one interval. For example, <c>[2000, 2010)</c> minus <c>[2005, 2015)</c> is <c>[2000, 2005)</c>.</description></item>
    /// <item><description>Strictly inside: two intervals. For example, <c>[2000, 2010)</c> minus <c>[2003, 2005)</c> is <c>[2000, 2003)</c> and <c>[2005, 2010)</c>.</description></item>
    /// <item><description>Encloses this interval: no intervals. For example, <c>[2003, 2005)</c> minus <c>[2000, 2010)</c> is empty.</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    [Pure]
    public Interval[] Difference(Interval interval)
    {
        if (IsEmpty)
        {
            return [];
        }
        if (!Intersects(interval))
        {
            return [this];
        }
        return Pieces(start, interval.start, interval.end, end);
    }

    /// <summary>
    /// Returns the instants that are in one of the two intervals but not both,
    /// as zero, one or two non-empty intervals in ascending order.
    /// </summary>
    /// <param name="interval">Interval to compare with.</param>
    /// <returns>The non-empty parts covered by exactly one of the two intervals.</returns>
    /// <remarks>
    /// <para>
    /// The symmetric difference is everything covered by exactly one of the two intervals: both intervals together,
    /// minus the part where they overlap. The result is the same whichever interval this method is called on.
    /// </para>
    /// <para>
    /// Empty intervals contain no instants, so they contribute nothing. If one interval is empty, the result is the
    /// other interval. If both are empty, the result is an empty array.
    /// </para>
    /// <para>
    /// Examples:
    /// <list type="bullet">
    /// <item><description>Separated by a gap: both intervals. For example, <c>[2000, 2010)</c> and <c>[2015, 2020)</c> give <c>[2000, 2010)</c> and <c>[2015, 2020)</c>.</description></item>
    /// <item><description>Abutting: one interval covering both. For example, <c>[2000, 2010)</c> and <c>[2010, 2020)</c> give <c>[2000, 2020)</c>.</description></item>
    /// <item><description>Overlapping: two intervals, the parts outside the overlap. For example, <c>[2000, 2010)</c> and <c>[2005, 2015)</c> give <c>[2000, 2005)</c> and <c>[2010, 2015)</c>.</description></item>
    /// <item><description>One strictly inside the other: two intervals. For example, <c>[2000, 2010)</c> and <c>[2003, 2005)</c> give <c>[2000, 2003)</c> and <c>[2005, 2010)</c>.</description></item>
    /// <item><description>Sharing a start or an end: one interval. For example, <c>[2000, 2010)</c> and <c>[2000, 2005)</c> give <c>[2005, 2010)</c>.</description></item>
    /// <item><description>Equal: no intervals. For example, <c>[2000, 2010)</c> and <c>[2000, 2010)</c> give an empty array.</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    [Pure]
    public Interval[] SymmetricDifference(Interval interval)
    {
        // Empty intervals contribute no instants.
        if (interval.IsEmpty)
        {
            return IsEmpty ? [] : [this];
        }
        if (IsEmpty)
        {
            return [interval];
        }
        if (!Intersects(interval))
        {
            var first = start <= interval.start ? this : interval;
            var second = start <= interval.start ? interval : this;
            return first.end == second.start
                ? [new Interval(first.start, second.end)]
                : [first, second];
        }
        return Pieces(
            Instant.Min(start, interval.start), Instant.Max(start, interval.start),
            Instant.Min(end, interval.end), Instant.Max(end, interval.end));
    }

    /// <summary>
    /// Returns the non-empty intervals among [firstStart, firstEnd) and [secondStart, secondEnd), in that order.
    /// </summary>
    private static Interval[] Pieces(Instant firstStart, Instant firstEnd, Instant secondStart, Instant secondEnd)
    {
        var hasFirst = firstStart < firstEnd;
        var hasSecond = secondStart < secondEnd;
        if (hasFirst && hasSecond)
        {
            return [new Interval(firstStart, firstEnd), new Interval(secondStart, secondEnd)];
        }
        if (hasFirst)
        {
            return [new Interval(firstStart, firstEnd)];
        }
        if (hasSecond)
        {
            return [new Interval(secondStart, secondEnd)];
        }
        return [];
    }

    /// <summary>
    /// Deconstruct this value into its components.
    /// </summary>
    /// <param name="start">The start of the interval.</param>
    /// <param name="end">The end of the interval.</param>
    [Pure]
    public void Deconstruct(out Instant? start, out Instant? end)
    {
        start = this.start.IsValid ? Start : (Instant?) null;
        end = this.end.IsValid ? End : (Instant?) null;
    }

    #region Implementation of IEquatable<Interval>
    /// <summary>
    /// Indicates whether the value of this interval is equal to the value of the specified interval.
    /// See the type documentation for a description of equality semantics.
    /// </summary>
    /// <param name="other">The value to compare with this instance.</param>
    /// <returns>
    /// true if the value of this instant is equal to the value of the <paramref name="other" /> parameter;
    /// otherwise, false.
    /// </returns>
    public bool Equals(Interval other) => start == other.start && end == other.end;
    #endregion

    #region object overrides

    /// <summary>
    /// Determines whether the specified <see cref="System.Object" /> is equal to this instance.
    /// See the type documentation for a description of equality semantics.
    /// </summary>
    /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
    /// <returns>
    /// <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance;
    /// otherwise, <c>false</c>.
    /// </returns>
    public override bool Equals(object? obj) => obj is Interval other && Equals(other);

    /// <summary>
    /// Returns the hash code for this instance.
    /// See the type documentation for a description of equality semantics.
    /// </summary>
    /// <returns>
    /// A 32-bit signed integer that is the hash code for this instance.
    /// </returns>
    /// <filterpriority>2</filterpriority>
    public override int GetHashCode() => HashCodeHelper.Hash(start, end);

    /// <summary>
    /// Returns a string representation of this interval, in extended ISO-8601 format: the format
    /// is "start/end" where each instant uses a format of "uuuu'-'MM'-'dd'T'HH':'mm':'ss;FFFFFFFFF'Z'".
    /// If the start or end is infinite, the relevant part uses "StartOfTime" or "EndOfTime" to
    /// represent this.
    /// </summary>
    /// <returns>A string representation of this interval.</returns>
    public override string ToString()
    {
        var pattern = InstantPattern.ExtendedIso;
        return Invariant($"{pattern.Format(start)}/{pattern.Format(end)}");
    }
    #endregion

    #region Operators
    /// <summary>
    /// Implements the operator ==.
    /// See the type documentation for a description of equality semantics.
    /// </summary>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns>The result of the operator.</returns>
    public static bool operator ==(Interval left, Interval right) => left.Equals(right);

    /// <summary>
    /// Implements the operator !=.
    /// See the type documentation for a description of equality semantics.
    /// </summary>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns>The result of the operator.</returns>
    public static bool operator !=(Interval left, Interval right) => !(left == right);
    #endregion

    #region XML serialization
    /// <summary>
    /// Adds the XML schema type describing the structure of the <see cref="Interval"/> XML serialization to the given <paramref name="xmlSchemaSet"/>.
    /// </summary>
    /// <param name="xmlSchemaSet">The XML schema set provided by <see cref="XmlSchemaExporter"/>.</param>
    /// <returns>The qualified name of the schema type that was added to the <paramref name="xmlSchemaSet"/>.</returns>
    public static XmlQualifiedName AddSchema(XmlSchemaSet xmlSchemaSet) => Xml.XmlSchemaDefinition.AddIntervalSchemaType(xmlSchemaSet);

    /// <inheritdoc />
    XmlSchema IXmlSerializable.GetSchema() => null!; // TODO(nullable): Return XmlSchema? when docfx works with that

    /// <inheritdoc />
    void IXmlSerializable.ReadXml(XmlReader reader)
    {
        Preconditions.CheckNotNull(reader, nameof(reader));
        var pattern = InstantPattern.ExtendedIso;
        Instant newStart = reader.MoveToAttribute("start") ? pattern.Parse(reader.Value).Value : Instant.BeforeMinValue;
        Instant newEnd = reader.MoveToAttribute("end") ? pattern.Parse(reader.Value).Value : Instant.AfterMaxValue;
        Unsafe.AsRef(in this) = new Interval(newStart, newEnd);
        // Consume the rest of this element, as per IXmlSerializable.ReadXml contract.
        reader.Skip();
    }

    /// <inheritdoc />
    void IXmlSerializable.WriteXml(XmlWriter writer)
    {
        Preconditions.CheckNotNull(writer, nameof(writer));
        var pattern = InstantPattern.ExtendedIso;
        if (HasStart)
        {
            writer.WriteAttributeString("start", pattern.Format(start));
        }
        if (HasEnd)
        {
            writer.WriteAttributeString("end", pattern.Format(end));
        }
    }
    #endregion
}
