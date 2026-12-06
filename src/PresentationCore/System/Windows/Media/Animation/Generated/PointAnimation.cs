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
using MS.Internal.PresentationCore;

namespace System.Windows.Media.Animation;

public class PointAnimation :
    PointAnimationBase
{
    public static readonly DependencyProperty FromProperty;

    public static readonly DependencyProperty ToProperty;

    public static readonly DependencyProperty ByProperty;


    public static readonly DependencyProperty EasingFunctionProperty;

    private AnimationType _animationType;
    private bool _isAnimationFunctionValid;

    private Point[] _keyValues;


    static PointAnimation()
    {
        var typeofProp = typeof(Point?);
        var typeofThis = typeof(PointAnimation);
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


    public PointAnimation()
    {
    }

    public PointAnimation(Point toValue, Duration duration)
        : this()
    {
        To = toValue;
        Duration = duration;
    }

    public PointAnimation(Point toValue, Duration duration, FillBehavior fillBehavior)
        : this()
    {
        To = toValue;
        Duration = duration;
        FillBehavior = fillBehavior;
    }

    public PointAnimation(Point fromValue, Point toValue, Duration duration)
        : this()
    {
        From = fromValue;
        To = toValue;
        Duration = duration;
    }

    public PointAnimation(Point fromValue, Point toValue, Duration duration, FillBehavior fillBehavior)
        : this()
    {
        From = fromValue;
        To = toValue;
        Duration = duration;
        FillBehavior = fillBehavior;
    }

    public Point? From
    {
        get => (Point?)GetValue(FromProperty);
        set => SetValueInternal(FromProperty, value);
    }

    public Point? To
    {
        get => (Point?)GetValue(ToProperty);
        set => SetValueInternal(ToProperty, value);
    }

    public Point? By
    {
        get => (Point?)GetValue(ByProperty);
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


    public new PointAnimation Clone()
    {
        return (PointAnimation)base.Clone();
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
        return new PointAnimation();
    }


    protected override Point GetCurrentValueCore(Point defaultOriginValue, Point defaultDestinationValue,
        AnimationClock animationClock)
    {
        Debug.Assert(animationClock.CurrentState != ClockState.Stopped);

        if (!_isAnimationFunctionValid) ValidateAnimationFunction();

        var progress = animationClock.CurrentProgress.Value;

        var easingFunction = EasingFunction;
        if (easingFunction != null) progress = easingFunction.Ease(progress);

        Point from = new();
        Point to = new();
        Point accumulated = new();
        Point foundation = new();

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
                to = AnimatedTypeHelpers.AddPoint(_keyValues[0], _keyValues[1]);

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
            && !AnimatedTypeHelpers.IsValidAnimationValuePoint(defaultOriginValue))
            throw new InvalidOperationException(
                SR.Format(
                    SR.Animation_Invalid_DefaultValue,
                    GetType(),
                    "origin",
                    defaultOriginValue.ToString(CultureInfo.InvariantCulture)));

        if (validateDestination
            && !AnimatedTypeHelpers.IsValidAnimationValuePoint(defaultDestinationValue))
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
                var accumulator = AnimatedTypeHelpers.SubtractPoint(to, from);

                accumulated = AnimatedTypeHelpers.ScalePoint(accumulator, currentRepeat);
            }
        }

        // return foundation + accumulated + from + ((to - from) * progress)

        return AnimatedTypeHelpers.AddPoint(
            foundation,
            AnimatedTypeHelpers.AddPoint(
                accumulated,
                AnimatedTypeHelpers.InterpolatePoint(from, to, progress)));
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
                _keyValues = new Point[2];
                _keyValues[0] = From.Value;
                _keyValues[1] = To.Value;
            }
            else if (By.HasValue)
            {
                _animationType = AnimationType.FromBy;
                _keyValues = new Point[2];
                _keyValues[0] = From.Value;
                _keyValues[1] = By.Value;
            }
            else
            {
                _animationType = AnimationType.From;
                _keyValues = new Point[1];
                _keyValues[0] = From.Value;
            }
        }
        else if (To.HasValue)
        {
            _animationType = AnimationType.To;
            _keyValues = new Point[1];
            _keyValues[0] = To.Value;
        }
        else if (By.HasValue)
        {
            _animationType = AnimationType.By;
            _keyValues = new Point[1];
            _keyValues[0] = By.Value;
        }

        _isAnimationFunctionValid = true;
    }


    private static void AnimationFunction_Changed(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var a = (PointAnimation)d;

        a._isAnimationFunctionValid = false;
        a.PropertyChanged(e.Property);
    }

    private static bool ValidateFromToOrByValue(object value)
    {
        var typedValue = (Point?)value;

        if (typedValue.HasValue) return AnimatedTypeHelpers.IsValidAnimationValuePoint(typedValue.Value);

        return true;
    }
}