// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* This object includes a Storyboard reference.  When triggered, the Storyboard
*  seeks to the given offset.
*
*
\***************************************************************************/

using System.ComponentModel;

// DefaultValueAttribute

namespace System.Windows.Media.Animation;

public sealed class SeekStoryboard : ControllableStoryboardAction
{
    private TimeSpan _offset = TimeSpan.Zero;

    private TimeSeekOrigin _origin = TimeSeekOrigin.BeginTime;

    // [DefaultValue(TimeSpan.Zero)] - not usable because TimeSpan.Zero is not a constant expression.
    public TimeSpan Offset
    {
        get => _offset;
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "SeekStoryboard"));
            // TimeSpan is a struct and can't be null - hence no ArgumentNullException check.
            _offset = value;
        }
    }


    [DefaultValue(TimeSeekOrigin.BeginTime)]
    public TimeSeekOrigin Origin
    {
        get => _origin;
        set
        {
            if (IsSealed) throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed, "SeekStoryboard"));

            if (value is TimeSeekOrigin.BeginTime
                or TimeSeekOrigin
                    .Duration) // FxCop doesn't like Enum.IsDefined, probably need some central validation mechanism.
                _origin = value;
            else
                throw new ArgumentException(SR.Storyboard_UnrecognizedTimeSeekOrigin);
        }
    }

    // Because we can't use [DefaultValue(TimeSpan.Zero)] - TimeSpan.Zero is not a constant expression.
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeOffset()
    {
        return !TimeSpan.Zero.Equals(_offset);
    }

    internal override void Invoke(FrameworkElement containingFE, FrameworkContentElement containingFCE,
        Storyboard storyboard)
    {
        Debug.Assert(containingFE != null || containingFCE != null,
            "Caller of internal function failed to verify that we have a FE or FCE - we have neither.");

        if (containingFE != null)
            storyboard.Seek(containingFE, Offset, Origin);
        else
            storyboard.Seek(containingFCE, Offset, Origin);
    }
}