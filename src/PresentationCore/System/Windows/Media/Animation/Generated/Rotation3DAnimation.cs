// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Globalization;
using System.Windows.Media.Media3D;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationCore;

namespace System.Windows.Media.Animation;

public class Rotation3DAnimation :
    Rotation3DAnimationBase
{
    public static readonly DependencyProperty FromProperty;

    public static readonly DependencyProperty ToProperty;

    public static readonly DependencyProperty ByProperty;


    public static readonly DependencyProperty EasingFunctionProperty;

    private AnimationType _animationType;
    private bool _isAnimationFunctionValid;

    private Rotation3D[] _keyValues;


    static Rotation3DAnimation()
    {
        var typeofProp = typeof(Rotation3D);
        var typeofThis = typeof(Rotation3DAnimation);
        PropertyChangedCallback propCallback = AnimationFunction_Changed;
        ValidateValueCallback validateCallback = ValidateFromToOrByValue;

        FromProperty = DependencyProperty.Register(
            "From",
            typeofProp,
            typeofThis,
            new PropertyMetadata(null, propCallback),
            validateCallback);

        ToProperty = DependencyProperty.Register(
            "To",
            typeofProp,
            typeofThis,
            new PropertyMetadata(null, propCallback),
            validateCallback);

        ByProperty = DependencyProperty.Register(
            "By",
            typeofProp,
            typeofThis,
            new PropertyMetadata(null, propCallback),
            validateCallback);

        EasingFunctionProperty = DependencyProperty.Register(
            "EasingFunction",
            typeof(IEasingFunction),
            typeofThis);
    }


    public Rotation3DAnimation()
    {
    }

    public Rotation3DAnimation(Rotation3D toValue, Duration duration)
        : this()
    {
        To = toValue;
        Duration = duration;
    }

    public Rotation3DAnimation(Rotation3D toValue, Duration duration, FillBehavior fillBehavior)
        : this()
    {
        To = toValue;
        Duration = duration;
        FillBehavior = fillBehavior;
    }

    public Rotation3DAnimation(Rotation3D fromValue, Rotation3D toValue, Duration duration)
        : this()
    {
        From = fromValue;
        To = toValue;
        Duration = duration;
    }

    public Rotation3DAnimation(Rotation3D fromValue, Rotation3D toValue, Duration duration, FillBehavior fillBehavior)
        : this()
    {
        From = fromValue;
        To = toValue;
        Duration = duration;
        FillBehavior = fillBehavior;
    }

    public Rotation3D From
    {
        get => (Rotation3D)GetValue(FromProperty);
        set => SetValueInternal(FromProperty, value);
    }

    public Rotation3D To
    {
        get => (Rotation3D)GetValue(ToProperty);
        set => SetValueInternal(ToProperty, value);
    }

    public Rotation3D By
    {
        get => (Rotation3D)GetValue(ByProperty);
        set => SetValueInternal(ByProperty, value);
    }

    public IEasingFunction EasingFunction
    {
        get => (IEasingFunction)GetValue(EasingFunctionProperty);
        set => SetValueInternal(EasingFunctionProperty, value);
    }

    public bool IsAdditive
    {
        get => (bool)GetValue(IsAdditiveProperty);
        set => SetValueInternal(IsAdditiveProperty, BooleanBoxes.Box(value));
    }

    public bool IsCumulative
    {
        get => (bool)GetValue(IsCumulativeProperty);
        set => SetValueInternal(IsCumulativeProperty, BooleanBoxes.Box(value));
    }


    public new Rotation3DAnimation Clone()
    {
        return (Rotation3DAnimation)base.Clone();
    }

    //
    // Note that we don't override the Clone virtuals (CloneCore, CloneCurrentValueCore,
    // GetAsFrozenCore, and GetCurrentValueAsFrozenCore) even though this class has state
    // not stored in a DP.
    // 
    // We don't need to clone _animationType and _keyValues because they are the the cached 
    // results of animation function validation, which can be recomputed.  The other remaining
    // field, isAnimationFunctionValid, defaults to false, which causes this recomputation to happen.
    //

    protected override Freezable CreateInstanceCore()
    {
        return new Rotation3DAnimation();
    }


    protected override Rotation3D GetCurrentValueCore(Rotation3D defaultOriginValue, Rotation3D defaultDestinationValue,
        AnimationClock animationClock)
    {
        Debug.Assert(animationClock.CurrentState != ClockState.Stopped);

        if (!_isAnimationFunctionValid) ValidateAnimationFunction();

        var progress = animationClock.CurrentProgress.Value;

        var easingFunction = EasingFunction;
        if (easingFunction != null) progress = easingFunction.Ease(progress);

        var from = Rotation3D.Identity;
        var to = Rotation3D.Identity;
        var accumulated = Rotation3D.Identity;
        var foundation = Rotation3D.Identity;

        // need to validate the default origin and destination values if 
        // the animation uses them as the from, to, or foundation values
        var validateOrigin = false;
        var validateDestination = false;

        switch (_animationType)
        {
            case AnimationType.Automatic:

                from = defaultOriginValue;
                to = defaultDestinationValue;

                validateOrigin = true;
                validateDestination = true;

                break;

            case AnimationType.From:

                from = _keyValues[0];
                to = defaultDestinationValue;

                validateDestination = true;

                break;

            case AnimationType.To:

                from = defaultOriginValue;
                to = _keyValues[0];

                validateOrigin = true;

                break;

            case AnimationType.By:

                // According to the SMIL specification, a By animation is
                // always additive.  But we don't force this so that a
                // user can re-use a By animation and have it replace the
                // animations that precede it in the list without having
                // to manually set the From value to the base value.

                to = _keyValues[0];
                foundation = defaultOriginValue;

                validateOrigin = true;

                break;

            case AnimationType.FromTo:

                from = _keyValues[0];
                to = _keyValues[1];

                if (IsAdditive)
                {
                    foundation = defaultOriginValue;
                    validateOrigin = true;
                }

                break;

            case AnimationType.FromBy:

                from = _keyValues[0];
                to = AnimatedTypeHelpers.AddRotation3D(_keyValues[0], _keyValues[1]);

                if (IsAdditive)
                {
                    foundation = defaultOriginValue;
                    validateOrigin = true;
                }

                break;

            default:

                Debug.Fail("Unknown animation type.");

                break;
        }

        if (validateOrigin
            && !AnimatedTypeHelpers.IsValidAnimationValueRotation3D(defaultOriginValue))
            throw new InvalidOperationException(
                SR.Format(
                    SR.Animation_Invalid_DefaultValue,
                    GetType(),
                    "origin",
                    defaultOriginValue.ToString(CultureInfo.InvariantCulture)));

        if (validateDestination
            && !AnimatedTypeHelpers.IsValidAnimationValueRotation3D(defaultDestinationValue))
            throw new InvalidOperationException(
                SR.Format(
                    SR.Animation_Invalid_DefaultValue,
                    GetType(),
                    "destination",
                    defaultDestinationValue.ToString(CultureInfo.InvariantCulture)));


        if (IsCumulative)
        {
            var currentRepeat = (double)(animationClock.CurrentIteration - 1);

            if (currentRepeat > 0.0)
            {
                var accumulator = AnimatedTypeHelpers.SubtractRotation3D(to, from);

                accumulated = AnimatedTypeHelpers.ScaleRotation3D(accumulator, currentRepeat);
            }
        }

        // return foundation + accumulated + from + ((to - from) * progress)

        return AnimatedTypeHelpers.AddRotation3D(
            foundation,
            AnimatedTypeHelpers.AddRotation3D(
                accumulated,
                AnimatedTypeHelpers.InterpolateRotation3D(from, to, progress)));
    }

    private void ValidateAnimationFunction()
    {
        _animationType = AnimationType.Automatic;
        _keyValues = null;

        if (From != null)
        {
            if (To != null)
            {
                _animationType = AnimationType.FromTo;
                _keyValues = new Rotation3D[2];
                _keyValues[0] = From;
                _keyValues[1] = To;
            }
            else if (By != null)
            {
                _animationType = AnimationType.FromBy;
                _keyValues = new Rotation3D[2];
                _keyValues[0] = From;
                _keyValues[1] = By;
            }
            else
            {
                _animationType = AnimationType.From;
                _keyValues = new Rotation3D[1];
                _keyValues[0] = From;
            }
        }
        else if (To != null)
        {
            _animationType = AnimationType.To;
            _keyValues = new Rotation3D[1];
            _keyValues[0] = To;
        }
        else if (By != null)
        {
            _animationType = AnimationType.By;
            _keyValues = new Rotation3D[1];
            _keyValues[0] = By;
        }

        _isAnimationFunctionValid = true;
    }


    private static void AnimationFunction_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var a = (Rotation3DAnimation)d;

        a._isAnimationFunctionValid = false;
        a.PropertyChanged(e.Property);
    }

    private static bool ValidateFromToOrByValue(object value)
    {
        var typedValue = (Rotation3D)value;

        if (typedValue != null) return AnimatedTypeHelpers.IsValidAnimationValueRotation3D(typedValue);

        return true;
    }
}