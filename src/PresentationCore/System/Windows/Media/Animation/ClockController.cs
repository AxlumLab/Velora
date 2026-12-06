// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Threading;
using MS.Internal;

namespace System.Windows.Media.Animation;

public sealed class ClockController : DispatcherObject
{
    internal ClockController(Clock owner)
    {
        Debug.Assert(owner != null, "ClockController must have a non-null owner.");
        Clock = owner;
    }


    public Clock Clock { get; }

    public double SpeedRatio
    {
        get => Clock.InternalGetSpeedRatio();
        set
        {
            if (value < 0 || value > double.MaxValue || double.IsNaN(value))
                throw new ArgumentException(SR.Timing_InvalidArgFinitePositive, nameof(value));

            Clock.InternalSetSpeedRatio(value);
        }
    }


    // Internally, Begin works similarly to Seek, in that it preschedules a seek in
    // the Clock to the zero position.
    public void Begin()
    {
        Clock.InternalBegin();
    }

    // Internally, SkipToFill works similarly to Seek, in that it preschedules a seek in
    // the Clock to the Fill position.
    public void SkipToFill()
    {
        Clock.InternalSkipToFill();
    }

    public void Pause()
    {
        Clock.InternalPause();
    }

    public void Resume()
    {
        Clock.InternalResume();
    }

    public void Seek(TimeSpan offset, TimeSeekOrigin origin)
    {
        // IF YOU CHANGE THIS CODE:
        // This code is very similar to that in SeekAlignedToLastTick and is duplicated
        // in each method so that exceptions will be thrown from the public 
        // method the user has called. You probably need to change both methods.

        if (!TimeEnumHelper.IsValidTimeSeekOrigin(origin))
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, "TimeSeekOrigin"));

        if (origin == TimeSeekOrigin.Duration)
        {
            var duration = Clock.ResolvedDuration;

            if (!duration.HasTimeSpan)
                // Can't seek relative to the Duration if it has been specified as Forever or if
                // it has not yet been resolved.
                throw new InvalidOperationException(SR.Timing_SeekDestinationIndefinite);

            offset += duration.TimeSpan;
        }

        // Any offset greater than zero is OK here. If it's past the effective
        // duration it means execute the FillBehavior.
        if (offset < TimeSpan.Zero) throw new InvalidOperationException(SR.Timing_SeekDestinationNegative);

        Clock.InternalSeek(offset);
    }


    public void SeekAlignedToLastTick(TimeSpan offset, TimeSeekOrigin origin)
    {
        // IF YOU CHANGE THIS CODE:
        // This code is very similar to that in Seek and is duplicated
        // in each method so that exceptions will be thrown from the public 
        // method the user has called. You probably need to change both methods.

        if (!TimeEnumHelper.IsValidTimeSeekOrigin(origin))
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, "TimeSeekOrigin"));

        if (origin == TimeSeekOrigin.Duration)
        {
            var duration = Clock.ResolvedDuration;

            if (!duration.HasTimeSpan)
                // Can't seek relative to the Duration if it has been specified as Forevor or if
                // it has not yet been resolved.
                throw new InvalidOperationException(SR.Timing_SeekDestinationIndefinite);

            offset += duration.TimeSpan;
        }

        // Any offset greater than zero is OK here. If it's past the effective
        // duration it means execute the FillBehavior.
        if (offset < TimeSpan.Zero) throw new InvalidOperationException(SR.Timing_SeekDestinationNegative);

        Clock.InternalSeekAlignedToLastTick(offset);
    }

    public void Stop()
    {
        Clock.InternalStop();
    }

    public void Remove()
    {
        Clock.InternalRemove();
    }
}