// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Threading;

internal struct PriorityRange
{
    public static readonly PriorityRange
        All = new(DispatcherPriority.Inactive, DispatcherPriority.Send, true); // NOTE: should be Priority

    public static readonly PriorityRange
        None = new(DispatcherPriority.Invalid, DispatcherPriority.Invalid, true); // NOTE: should be Priority

    public PriorityRange(DispatcherPriority min, DispatcherPriority max) : this() // NOTE: should be Priority
    {
        Initialize(min, true, max, true);
    }

    public PriorityRange(DispatcherPriority min, bool isMinInclusive, DispatcherPriority max, bool isMaxInclusive) :
        this() // NOTE: should be Priority
    {
        Initialize(min, isMinInclusive, max, isMaxInclusive);
    }

    public DispatcherPriority Min { get; private set; }

    public DispatcherPriority Max { get; private set; }

    public bool IsMinInclusive { get; private set; }

    public bool IsMaxInclusive { get; private set; }

    public bool IsValid =>
        // return _min != null && _min.IsValid && _max != null && _max.IsValid;
        Min > DispatcherPriority.Invalid && Min <= DispatcherPriority.Send &&
        Max > DispatcherPriority.Invalid && Max <= DispatcherPriority.Send;

    public bool Contains(DispatcherPriority priority) // NOTE: should be Priority
    {
        /*
        if (priority == null || !priority.IsValid)
        {
            return false;
        }
        */
        if (priority is <= DispatcherPriority.Invalid or > DispatcherPriority.Send) return false;

        if (!IsValid) return false;

        var contains = false;

        if (IsMinInclusive)
            contains = priority >= Min;
        else
            contains = priority > Min;

        if (contains)
        {
            if (IsMaxInclusive)
                contains = priority <= Max;
            else
                contains = priority < Max;
        }

        return contains;
    }

    public bool Contains(PriorityRange priorityRange)
    {
        if (!priorityRange.IsValid) return false;

        if (!IsValid) return false;

        var contains = false;

        if (priorityRange.IsMinInclusive)
        {
            contains = Contains(priorityRange.Min);
        }
        else
        {
            if (priorityRange.Min >= Min && priorityRange.Min < Max) contains = true;
        }

        if (contains)
        {
            if (priorityRange.IsMaxInclusive)
            {
                contains = Contains(priorityRange.Max);
            }
            else
            {
                if (priorityRange.Max > Min && priorityRange.Max <= Max) contains = true;
            }
        }

        return contains;
    }

    public override bool Equals(object o)
    {
        if (o is PriorityRange) return Equals((PriorityRange)o);

        return false;
    }

    public bool Equals(PriorityRange priorityRange)
    {
        return priorityRange.Min == Min &&
               priorityRange.IsMinInclusive == IsMinInclusive &&
               priorityRange.Max == Max &&
               priorityRange.IsMaxInclusive == IsMaxInclusive;
    }

    public static bool operator ==(PriorityRange priorityRange1, PriorityRange priorityRange2)
    {
        return priorityRange1.Equals(priorityRange2);
    }

    public static bool operator !=(PriorityRange priorityRange1, PriorityRange priorityRange2)
    {
        return !(priorityRange1 == priorityRange2);
    }

    public override int GetHashCode()
    {
        return base.GetHashCode();
    }

    private void
        Initialize(DispatcherPriority min, bool isMinInclusive, DispatcherPriority max,
            bool isMaxInclusive) // NOTE: should be Priority
    {
        /*
        if(min == null)
        {
            throw new ArgumentNullException("min");
        }

        if (!min.IsValid)
        {
            throw new ArgumentException("Invalid priority.", "min");
        }
        */
        if (min is < DispatcherPriority.Invalid or > DispatcherPriority.Send)
            // If we move to a Priority class, this exception will have to change too.
            throw new InvalidEnumArgumentException("min", (int)min, typeof(DispatcherPriority));
        if (min == DispatcherPriority.Inactive) throw new ArgumentException(SR.InvalidPriority, nameof(min));

        /*
        if(max == null)
        {
            throw new ArgumentNullException("max");
        }

        if (!max.IsValid)
        {
            throw new ArgumentException("Invalid priority.", "max");
        }
        */
        if (max is < DispatcherPriority.Invalid or > DispatcherPriority.Send)
            // If we move to a Priority class, this exception will have to change too.
            throw new InvalidEnumArgumentException("max", (int)max, typeof(DispatcherPriority));
        if (max == DispatcherPriority.Inactive) throw new ArgumentException(SR.InvalidPriority, nameof(max));

        if (max < min) throw new ArgumentException(SR.InvalidPriorityRangeOrder);

        Min = min;
        IsMinInclusive = isMinInclusive;
        Max = max;
        IsMaxInclusive = isMaxInclusive;
    }

    // This is a constructor for our special static members.
    private PriorityRange(DispatcherPriority min, DispatcherPriority max, bool ignored) // NOTE: should be Priority
    {
        Min = min;
        IsMinInclusive = true;
        Max = max;
        IsMaxInclusive = true;
    }
}