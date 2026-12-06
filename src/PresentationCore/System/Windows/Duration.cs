// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows;

[TypeConverter(typeof(DurationConverter))]
public readonly struct Duration
{
    private readonly TimeSpan _timeSpan;
    private readonly DurationType _durationType;

    public Duration(TimeSpan timeSpan)
    {
        if (timeSpan < TimeSpan.Zero)
            throw new ArgumentException(SR.Timing_InvalidArgNonNegative, nameof(timeSpan));

        _durationType = DurationType.TimeSpan;
        _timeSpan = timeSpan;
    }

    private Duration(DurationType durationType)
    {
        Debug.Assert(durationType is DurationType.Automatic or DurationType.Forever);

        _durationType = durationType;
    }


    //
    // Since Duration has two special values, for comparison purposes 
    // Duration.Forever behaves like Double.PositiveInfinity and
    // Duration.Automatic behaves almost entirely like Double.NaN
    // Any comparision with Automatic returns false, except for ==.
    // Unlike NaN, Automatic == Automatic is true.
    //


    public static implicit operator Duration(TimeSpan timeSpan)
    {
        if (timeSpan < TimeSpan.Zero)
            throw new ArgumentException(SR.Timing_InvalidArgNonNegative, nameof(timeSpan));

        return new Duration(timeSpan);
    }

    public static Duration operator +(Duration t1, Duration t2)
    {
        if (t1.HasTimeSpan && t2.HasTimeSpan) return new Duration(t1._timeSpan + t2._timeSpan);

        if (t1._durationType != DurationType.Automatic
            && t2._durationType != DurationType.Automatic)
            // Neither t1 nor t2 are Automatic, so one is Forever
            // while the other is Forever or a TimeSpan.  Either way 
            // the sum is Forever.
            return Forever;

        // Automatic + anything is Automatic
        return Automatic;
    }

    public static Duration operator -(Duration t1, Duration t2)
    {
        if (t1.HasTimeSpan && t2.HasTimeSpan) return new Duration(t1._timeSpan - t2._timeSpan);

        if (t1._durationType == DurationType.Forever
            && t2.HasTimeSpan)
            // The only way for the result to be Forever is
            // if t1 is Forever and t2 is a TimeSpan
            return Forever;

        // This covers the following conditions:
        // Forever - Forever
        // TimeSpan - Forever
        // TimeSpan - Automatic
        // Forever - Automatic
        // Automatic - Automatic
        // Automatic - Forever
        // Automatic - TimeSpan
        return Automatic;
    }

    public static bool operator ==(Duration t1, Duration t2)
    {
        return t1.Equals(t2);
    }

    public static bool operator !=(Duration t1, Duration t2)
    {
        return !t1.Equals(t2);
    }

    public static bool operator >(Duration t1, Duration t2)
    {
        if (t1.HasTimeSpan && t2.HasTimeSpan) return t1._timeSpan > t2._timeSpan;

        if (t1.HasTimeSpan && t2._durationType == DurationType.Forever)
            // TimeSpan > Forever is false;
            return false;

        if (t1._durationType == DurationType.Forever && t2.HasTimeSpan)
            // Forever > TimeSpan is true;
            return true;

        // Cases covered:
        // Either t1 or t2 are Automatic, 
        // or t1 and t2 are both Forever 
        return false;
    }

    public static bool operator >=(Duration t1, Duration t2)
    {
        if (t1._durationType == DurationType.Automatic && t2._durationType == DurationType.Automatic)
            // Automatic == Automatic
            return true;

        if (t1._durationType == DurationType.Automatic || t2._durationType == DurationType.Automatic)
            // Automatic compared to anything else is false
            return false;

        return !(t1 < t2);
    }

    public static bool operator <(Duration t1, Duration t2)
    {
        if (t1.HasTimeSpan && t2.HasTimeSpan) return t1._timeSpan < t2._timeSpan;

        if (t1.HasTimeSpan && t2._durationType == DurationType.Forever)
            // TimeSpan < Forever is true;
            return true;

        if (t1._durationType == DurationType.Forever && t2.HasTimeSpan)
            // Forever < TimeSpan is true;
            return false;

        // Cases covered:
        // Either t1 or t2 are Automatic, 
        // or t1 and t2 are both Forever 
        return false;
    }

    public static bool operator <=(Duration t1, Duration t2)
    {
        if (t1._durationType == DurationType.Automatic && t2._durationType == DurationType.Automatic)
            // Automatic == Automatic
            return true;

        if (t1._durationType == DurationType.Automatic || t2._durationType == DurationType.Automatic)
            // Automatic compared to anything else is false
            return false;

        return !(t1 > t2);
    }

    public static int Compare(Duration t1, Duration t2)
    {
        if (t1._durationType == DurationType.Automatic)
        {
            if (t2._durationType == DurationType.Automatic) return 0;

            return -1;
        }

        if (t2._durationType == DurationType.Automatic) return 1;

        // Neither are Automatic, do a standard comparison
        if (t1 < t2) return -1;

        if (t1 > t2) return 1;

        // Neither is greater than the other
        return 0;
    }

    public static Duration Plus(Duration duration)
    {
        return duration;
    }

    public static Duration operator +(Duration duration)
    {
        return duration;
    }


    public bool HasTimeSpan => _durationType == DurationType.TimeSpan;

    public static Duration Automatic => new(DurationType.Automatic);

    public static Duration Forever => new(DurationType.Forever);

    public TimeSpan TimeSpan =>
        HasTimeSpan ? _timeSpan : throw new InvalidOperationException(SR.Format(SR.Timing_NotTimeSpan, this));


    public Duration Add(Duration duration)
    {
        return this + duration;
    }

    public override bool Equals(object value)
    {
        return value is Duration duration && Equals(duration);
    }

    public bool Equals(Duration duration)
    {
        if (HasTimeSpan)
        {
            if (duration.HasTimeSpan) return _timeSpan == duration._timeSpan;

            return false;
        }

        return _durationType == duration._durationType;
    }

    public static bool Equals(Duration t1, Duration t2)
    {
        return t1.Equals(t2);
    }

    public override int GetHashCode()
    {
        return HasTimeSpan ? _timeSpan.GetHashCode() : _durationType.GetHashCode() + 17;
    }

    public Duration Subtract(Duration duration)
    {
        return this - duration;
    }

    public override string ToString()
    {
        return HasTimeSpan ? TypeDescriptor.GetConverter(_timeSpan).ConvertToString(_timeSpan) : ToStringInvariant();
    }

    internal string ToStringInvariant()
    {
        if (_durationType == DurationType.Forever)
            return "Forever";
        if (_durationType == DurationType.Automatic)
            return "Automatic";

        return _timeSpan.ToString();
    }


    private enum DurationType
    {
        Automatic,
        TimeSpan,
        Forever
    }
}