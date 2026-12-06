// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Globalization;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

namespace System.Windows.Media.Animation;

public class ThicknessAnimation :
    ThicknessAnimationBase
{
    public static readonly DependencyProperty FromProperty;

    public static readonly DependencyProperty ToProperty;

    public static readonly DependencyProperty ByProperty;


    public static readonly DependencyProperty EasingFunctionProperty;

    private AnimationType _animationType;
    private bool _isAnimationFunctionValid;

    private Thickness[] _keyValues;


    static ThicknessAnimation()
    {
        var typeofProp = typeof(Thickness?);
        var typeofThis = typeof(ThicknessAnimation);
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


    public ThicknessAnimation()
    {
    }

    public ThicknessAnimation(Thickness toValue, Duration duration)
        : this()
    {
        To = toValue;
        Duration = duration;
    }

    public ThicknessAnimation(Thickness toValue, Duration duration, FillBehavior fillBehavior)
        : this()
    {
        To = toValue;
        Duration = duration;
        FillBehavior = fillBehavior;
    }

    public ThicknessAnimation(Thickness fromValue, Thickness toValue, Duration duration)
        : this()
    {
        From = fromValue;
        To = toValue;
        Duration = duration;
    }

    public ThicknessAnimation(Thickness fromValue, Thickness toValue, Duration duration, FillBehavior fillBehavior)
        : this()
    {
        From = fromValue;
        To = toValue;
        Duration = duration;
        FillBehavior = fillBehavior;
    }

    public Thickness? From
    {
        get => (Thickness?)GetValue(FromProperty);
        set => SetValueInternal(FromProperty, value);
    }

    public Thickness? To
    {
        get => (Thickness?)GetValue(ToProperty);
        set => SetValueInternal(ToProperty, value);
    }

    public Thickness? By
    {
        get => (Thickness?)GetValue(ByProperty);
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


    public new ThicknessAnimation Clone()
    {
        return (ThicknessAnimation)base.Clone();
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
        return new ThicknessAnimation();
    }


    protected override Thickness GetCurrentValueCore(Thickness defaultOriginValue, Thickness defaultDestinationValue,
        AnimationClock animationClock)
    {
        Debug.Assert(animationClock.CurrentState != ClockState.Stopped);

        if (!_isAnimationFunctionValid) ValidateAnimationFunction();

        var progress = animationClock.CurrentProgress.Value;

        var easingFunction = EasingFunction;
        if (easingFunction != null) progress = easingFunction.Ease(progress);

        Thickness from = new();
        Thickness to = new();
        Thickness accumulated = new();
        Thickness foundation = new();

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
                to = AnimatedTypeHelpers.AddThickness(_keyValues[0], _keyValues[1]);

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
            && !AnimatedTypeHelpers.IsValidAnimationValueThickness(defaultOriginValue))
            throw new InvalidOperationException(
                SR.Format(
                    SR.Animation_Invalid_DefaultValue,
                    GetType(),
                    "origin",
                    defaultOriginValue.ToString(CultureInfo.InvariantCulture)));

        if (validateDestination
            && !AnimatedTypeHelpers.IsValidAnimationValueThickness(defaultDestinationValue))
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
                var accumulator = AnimatedTypeHelpers.SubtractThickness(to, from);

                accumulated = AnimatedTypeHelpers.ScaleThickness(accumulator, currentRepeat);
            }
        }

        // return foundation + accumulated + from + ((to - from) * progress)

        return AnimatedTypeHelpers.AddThickness(
            foundation,
            AnimatedTypeHelpers.AddThickness(
                accumulated,
                AnimatedTypeHelpers.InterpolateThickness(from, to, progress)));
    }

    private void ValidateAnimationFunction()
    {
        _animationType = AnimationType.Automatic;
        _keyValues = null;

        if (From.HasValue)
        {
            if (To.HasValue)
            {
                _animationType = AnimationType.FromTo;
                _keyValues = new Thickness[2];
                _keyValues[0] = From.Value;
                _keyValues[1] = To.Value;
            }
            else if (By.HasValue)
            {
                _animationType = AnimationType.FromBy;
                _keyValues = new Thickness[2];
                _keyValues[0] = From.Value;
                _keyValues[1] = By.Value;
            }
            else
            {
                _animationType = AnimationType.From;
                _keyValues = new Thickness[1];
                _keyValues[0] = From.Value;
            }
        }
        else if (To.HasValue)
        {
            _animationType = AnimationType.To;
            _keyValues = new Thickness[1];
            _keyValues[0] = To.Value;
        }
        else if (By.HasValue)
        {
            _animationType = AnimationType.By;
            _keyValues = new Thickness[1];
            _keyValues[0] = By.Value;
        }

        _isAnimationFunctionValid = true;
    }


    private static void AnimationFunction_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var a = (ThicknessAnimation)d;

        a._isAnimationFunctionValid = false;
        a.PropertyChanged(e.Property);
    }

    private static bool ValidateFromToOrByValue(object value)
    {
        var typedValue = (Thickness?)value;

        if (typedValue.HasValue) return AnimatedTypeHelpers.IsValidAnimationValueThickness(typedValue.Value);

        return true;
    }
}